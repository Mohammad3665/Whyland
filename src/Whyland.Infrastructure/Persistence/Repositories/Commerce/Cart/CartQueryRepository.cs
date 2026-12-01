using Whyland.Domain.Model.Commerce.Cart.Repositories;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Commerce.Cart;
using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Cart;

/// <summary>
/// Dapper-backed read side of the cart: turns the stored course ids into the catalog rows the cart page
/// and the checkout summary need.
/// </summary>
/// <remarks>
/// The ownership flag is a second statement over <c>UserCourses</c> rather than a join, because a join
/// on the course id alone would multiply a row by every other account that owns the course.
/// </remarks>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class CartQueryRepository(NpgsqlDataSource dataSource) : ICartQueryRepository
{
    private const string catalog = SchemaConstants.Catalog;
    private const string identity = SchemaConstants.Identity;
    private const string learning = SchemaConstants.Learning;

    /// <summary>Public prefix every stored image path is served under.</summary>
    private const string UploadsRoot = "/uploads/images/";

    /// <summary>Instructors of the course under the root alias, as one cell.</summary>
    private const string InstructorNameColumn = $"""
        (SELECT string_agg(DISTINCT iu."FirstName" || ' ' || iu."LastName", '، ')
         FROM {catalog}."CourseInstructors" ci
         JOIN {identity}."InstructorProfiles" ip ON ip."Id" = ci."InstructorProfileId"
         JOIN {identity}."Users" iu ON iu."Id" = ip."UserId"
         WHERE ci."CourseId" = t0."Id")
        """;

    /// <summary>The public image URL derived from the stored path (or passed through when rooted/absolute).</summary>
    private const string ImageUrlColumn = $"""
        CASE WHEN t0."MainImage" IS NULL OR t0."MainImage" = '' THEN NULL
             WHEN t0."MainImage" LIKE '/%' OR t0."MainImage" LIKE 'http://%' OR t0."MainImage" LIKE 'https://%' THEN t0."MainImage"
             ELSE '{UploadsRoot}' || t0."MainImage" END
        """;

    /// <summary>
    /// The price after the course-level discount, computed the same way the domain does (s7.2.5):
    /// the cart shows what the checkout would charge, not the list price.
    /// </summary>
    private const string FinalPriceColumn = """
        CASE
            WHEN t0."Price" IS NULL THEN NULL
            WHEN t0."DiscountType" = 1 THEN t0."Price" - (t0."Price" * t0."DiscountValue" / 100)
            WHEN t0."DiscountType" = 2 THEN GREATEST(t0."Price" - t0."DiscountValue", 0)
            ELSE t0."Price" END
        """;

    /// <inheritdoc />
    public async Task<IReadOnlyList<CartCourseRowDto>> GetCoursesAsync(
        UserId userId,
        IReadOnlyCollection<CourseId> courseIds,
        CancellationToken ct = default)
    {
        if (courseIds.Count == 0)
            return [];

        var ids = courseIds
            .Select(x => (object?)x.Value)
            .Distinct()
            .ToList();

        // Soft-deleted rows are read too: the caller has to tell "cannot be bought any more" from
        // "never existed", and both end up as a dropped line.
        var courses = await DapperFluentQueryBuilder<CourseEntity>.Create($"{catalog}.Courses", x => x.Id)
            .WhereIn(x => x.Id, ids)
            .ClearSelect()
            .SelectExpression(
                DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Id)),
                nameof(CartCourseRowDto.CourseId))
            .SelectExpression(
                DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Name)),
                nameof(CartCourseRowDto.Name))
            .SelectExpression(
                DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Slug)),
                nameof(CartCourseRowDto.Slug))
            .SelectExpression(
                DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Price)),
                nameof(CartCourseRowDto.Price))
            .SelectExpression(
                DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.IsSaleActive)),
                nameof(CartCourseRowDto.IsSaleActive))
            .SelectExpression(
                DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.IsDeleted)),
                nameof(CartCourseRowDto.IsDeleted))
            .SelectExpression(
                DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.DisplayStatus)),
                nameof(CartCourseRowDto.DisplayStatusValue))
            .SelectExpression(ImageUrlColumn, nameof(CartCourseRowDto.ImageUrl))
            .SelectExpression(FinalPriceColumn, nameof(CartCourseRowDto.FinalPrice))
            .SelectExpression(InstructorNameColumn, nameof(CartCourseRowDto.InstructorName))
            .GetAllAsync<CartCourseRowDto>(dataSource, ct);

        if (courses.Count == 0)
            return courses;

        var owned = await DapperFluentQueryBuilder<UserCourse>.Create($"{learning}.UserCourses", x => x.UserId)
            .Where(x => x.UserId, userId.Value)
            .WhereIn(x => x.CourseId, ids)
            .ClearSelect()
            .SelectExpression(
                DapperFluentQueryBuilder<UserCourse>.RootColumn(nameof(UserCourse.CourseId)),
                nameof(OwnedCourseRow.CourseId))
            .GetAllAsync<OwnedCourseRow>(dataSource, ct);

        var ownedIds = owned.Select(x => x.CourseId).ToHashSet();

        return courses
            .Select(x => ownedIds.Contains(x.CourseId) ? x with { IsOwned = true } : x)
            .ToList();
    }

    /// <summary>One row of the ownership lookup: the course the account already bought.</summary>
    /// <param name="CourseId">The owned course identifier.</param>
    private sealed record OwnedCourseRow(long CourseId);
}

using CourseFaqEntity = Whyland.Domain.Model.Catalog.CourseFaq.Entities.CourseFaq;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Catalog.CourseFaq;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Catalog.CourseFaq;

/// <summary>
/// Query-side repository for the <see cref="CourseFaq"/> aggregate.
/// Implemented with the shared Dapper query builder, so the table, the columns, the filters and the
/// ordering are declared once from typed properties instead of a hand-written statement.
/// </summary>
/// <param name="dataSource">
/// The <see cref="NpgsqlDataSource"/> used to open pooled connections to the PostgreSQL database.
/// </param>
public sealed class CourseFaqQueryRepository(NpgsqlDataSource dataSource) : ICourseFaqQueryRepository
{
    private const string catalog = SchemaConstants.Catalog;

    /// <summary>
    /// Returns the live FAQs of one course ordered by DisplayOrder, then by Id so two rows that
    /// share a position still come back in a stable order.
    /// </summary>
    /// <param name="courseId">The course whose FAQ items are read.</param>
    /// <param name="ct">Cancellation token.</param>
    public Task<IReadOnlyList<CourseFaqListItemDto>> GetForCourseAsync(
        CourseId courseId,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<CourseFaqEntity>.Create(
                $"{catalog}.CourseFaqs",
                x => x.Id,
                x => x.CourseId,
                x => x.Title,
                x => x.Description,
                x => x.DisplayOrder,
                x => x.IsActive,
                x => x.CreatedAt)
            .Where(x => x.CourseId, courseId.Value)
            .OrderBy(x => x.DisplayOrder)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<CourseFaqListItemDto>(dataSource, ct);

    /// <summary>Returns the soft-deleted questions of one course, newest deletion first.</summary>
    /// <param name="courseId">The course whose trashed questions are read.</param>
    /// <param name="ct">Cancellation token.</param>
    public Task<IReadOnlyList<CourseFaqTrashItemDto>> GetDeletedAsync(
        CourseId courseId,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<CourseFaqEntity>.Create(
                $"{catalog}.CourseFaqs",
                x => x.Id,
                x => x.CourseId,
                x => x.Title,
                x => x.Description,
                x => x.DisplayOrder,
                x => x.IsActive,
                x => x.CreatedAt,
                x => x.DeletedAt)
            .LeftJoin<UserEntity>($"{SchemaConstants.Identity}.Users", x => x.DeletedBy, u => u.Id, "du")
            .Builder
            .SelectExpression("du.\"FirstName\" || ' ' || du.\"LastName\"", nameof(CourseFaqTrashItemDto.DeletedByName))
            .Where(x => x.CourseId, courseId.Value)
            .Where(x => x.IsDeleted, true)
            .IgnoreQueryFilters()
            .OrderBy(x => x.DeletedAt, true)
            .GetAllAsync<CourseFaqTrashItemDto>(dataSource, ct);
}

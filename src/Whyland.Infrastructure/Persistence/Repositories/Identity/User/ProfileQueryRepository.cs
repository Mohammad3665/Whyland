using Whyland.Domain.Model.Commerce.Invoice.Entities;
using Whyland.Domain.Model.Commerce.Invoice.Identifiers;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;
using Whyland.Domain.Model.Commerce.Payment.Entities;
using Whyland.Domain.Model.Identity.User.Repositories;
using Whyland.Domain.Model.Interactions.FavoriteCourse.Entities;
using Whyland.Domain.Model.Learning.UserCourse.Entities;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Identity.Profile;
using Whyland.Shared.Enums;
using Whyland.Shared.Filters;

using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Infrastructure.Persistence.Repositories.Identity.User;

/// <summary>
/// Query repository behind the signed-in account's own pages. Every statement is scoped by the account
/// id the caller passes in — the id the cookie carries, never one a browser can choose — and every
/// statement is assembled by the shared query builder, like the rest of the query repositories.
/// </summary>
/// <remarks>
/// Each select list is written in the order its row record declares its fields, and each aggregate that
/// could multiply rows (instructors, categories, episode counts) is a correlated subquery instead of a
/// join, so one course stays one row.
/// </remarks>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class ProfileQueryRepository(NpgsqlDataSource dataSource) : IProfileQueryRepository
{
    private const string identity = SchemaConstants.Identity;
    private const string catalog = SchemaConstants.Catalog;
    private const string commerce = SchemaConstants.Commerce;
    private const string learning = SchemaConstants.Learning;
    private const string interactions = SchemaConstants.Interactions;

    /// <summary>Alias of the joined course row in the two course lists.</summary>
    private const string CourseAlias = "c";

    /// <summary>Alias of the joined order row in the payment list.</summary>
    private const string OrderAlias = "o";

    /// <summary>Public prefix every stored image path is served under.</summary>
    private const string UploadsRoot = "/uploads/images/";

    /// <summary>Instructors of the course under alias <c>c</c> as one cell.</summary>
    private const string InstructorNameColumn = $"""
        (SELECT string_agg(DISTINCT iu."FirstName" || ' ' || iu."LastName", '، ')
         FROM {catalog}."CourseInstructors" ci
         JOIN {identity}."InstructorProfiles" ip ON ip."Id" = ci."InstructorProfileId"
         JOIN {identity}."Users" iu ON iu."Id" = ip."UserId"
         WHERE ci."CourseId" = c."Id")
        """;

    /// <summary>Categories of the course under alias <c>c</c> as one cell.</summary>
    private const string CategoryNameColumn = $"""
        (SELECT string_agg(DISTINCT cat."Name", '، ')
         FROM {catalog}."CourseCategories" cc
         JOIN {catalog}."Categories" cat ON cat."Id" = cc."CategoryId" AND cat."IsDeleted" = FALSE
         WHERE cc."CourseId" = c."Id")
        """;

    /// <summary>The public image URL derived from the stored path (or passed through when rooted/absolute).</summary>
    private const string ImageUrlColumn = $"""
        CASE WHEN c."MainImage" IS NULL OR c."MainImage" = '' THEN NULL
             WHEN c."MainImage" LIKE '/%' OR c."MainImage" LIKE 'http://%' OR c."MainImage" LIKE 'https://%' THEN c."MainImage"
             ELSE '{UploadsRoot}' || c."MainImage" END
        """;

    /// <summary>The price after the discount that is actually active, for the favorite cards.</summary>
    private const string FinalPriceColumn = """
        CASE
            WHEN c."Price" IS NULL THEN NULL
            WHEN c."IsSaleActive" = FALSE OR c."DiscountValue" IS NULL THEN c."Price"
            WHEN c."DiscountType" = 1 THEN c."Price" - (c."Price" * c."DiscountValue" / 100)
            WHEN c."DiscountType" = 2 THEN GREATEST(c."Price" - c."DiscountValue", 0)
            ELSE c."Price" END
        """;

    /// <summary>Published episodes of the course under alias <c>c</c>.</summary>
    /// <remarks>
    /// Counts are cast to <c>int</c> because the row records declare them as <see cref="int"/>; the
    /// database answers <c>count(*)</c> with a bigint and Dapper matches constructor arguments by type.
    /// </remarks>
    private const string EpisodeCountColumn = $"""
        (SELECT count(*)::int FROM {catalog}."Episodes" e
         JOIN {catalog}."CourseSections" es ON es."Id" = e."SectionId"
         WHERE es."CourseId" = c."Id" AND e."IsDeleted" = FALSE)
        """;

    public Task<ProfileAccountDto?> GetAccountAsync(UserId userId, CancellationToken ct = default)
        => DapperFluentQueryBuilder<UserEntity>.Create($"{identity}.Users", x => x.Id)
            .LeftJoin<UserProfileEntity>($"{identity}.UserProfiles", u => u.Id, p => p.UserId)
            .Where(x => x.Id, userId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.FirstName)
            .Select(x => x.LastName)
            .Select(x => x.Email)
            .Select(x => x.PhoneNumber)
            .SelectFrom<UserProfileEntity>(p => p.Avatar)
            .SelectFrom<UserProfileEntity>(p => p.BirthDate)
            .SelectFrom<UserProfileEntity>(p => p.Gender)
            .Select(x => x.CreatedAt)
            // The hash itself is never read; only whether one exists, which the password page needs.
            .SelectExpression(
                $"({DapperFluentQueryBuilder<UserEntity>.RootColumn(nameof(UserEntity.PasswordHash))} IS NOT NULL)",
                nameof(ProfileAccountDto.HasPassword))
            .SelectExpression(
                $"(SELECT count(*) FROM {learning}.\"UserCourses\" uc WHERE uc.\"UserId\" = {DapperFluentQueryBuilder<UserEntity>.RootColumn(nameof(UserEntity.Id))})",
                nameof(ProfileAccountDto.CourseCount))
            .SelectExpression(
                $"(SELECT count(*) FROM {interactions}.\"FavoriteCourses\" fc WHERE fc.\"UserId\" = {DapperFluentQueryBuilder<UserEntity>.RootColumn(nameof(UserEntity.Id))})",
                nameof(ProfileAccountDto.FavoriteCount))
            .SelectExpression(
                $"(SELECT count(*) FROM {commerce}.\"Orders\" o WHERE o.\"UserId\" = {DapperFluentQueryBuilder<UserEntity>.RootColumn(nameof(UserEntity.Id))} AND o.\"IsDeleted\" = FALSE)",
                nameof(ProfileAccountDto.OrderCount))
            // The badge next to the name is whatever roles the account actually holds, read here so
            // the page never has to guess one from the account type.
            .SelectExpression(
                $"(SELECT string_agg(DISTINCT r.\"Title\", '، ') FROM {identity}.\"UserRoles\" ur JOIN {identity}.\"Roles\" r ON r.\"Id\" = ur.\"RoleId\" AND r.\"IsDeleted\" = FALSE WHERE ur.\"UserId\" = {DapperFluentQueryBuilder<UserEntity>.RootColumn(nameof(UserEntity.Id))})",
                nameof(ProfileAccountDto.RoleTitles))
            .Limit(1)
            .GetFirstOrDefaultAsync<ProfileAccountDto>(dataSource, ct);

    public Task<PagedResult<ProfileCourseItemDto>> GetCoursesAsync(
        UserId userId,
        int page,
        int pageSize,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<UserCourse>.Create($"{learning}.UserCourses", x => x.UserId)
            .Join<CourseEntity>($"{catalog}.Courses", uc => uc.CourseId, c => c.Id, CourseAlias)
            .Builder
            .Where(x => x.UserId, userId.Value)
            .WhereFrom<CourseEntity>(c => c.IsDeleted, false)
            .ClearSelect()
            .SelectExpression(DapperFluentQueryBuilder<UserCourse>.RootColumn(nameof(UserCourse.CourseId)), nameof(ProfileCourseItemDto.CourseId))
            .SelectExpression($"{Quote(CourseAlias, nameof(CourseEntity.Name))}", nameof(ProfileCourseItemDto.Name))
            .SelectExpression($"{Quote(CourseAlias, nameof(CourseEntity.Slug))}", nameof(ProfileCourseItemDto.Slug))
            .SelectExpression(ImageUrlColumn, nameof(ProfileCourseItemDto.ImageUrl))
            .SelectExpression(InstructorNameColumn, nameof(ProfileCourseItemDto.InstructorName))
            .SelectExpression(CategoryNameColumn, nameof(ProfileCourseItemDto.CategoryName))
            .SelectExpression(DapperFluentQueryBuilder<UserCourse>.RootColumn(nameof(UserCourse.PurchasedAt)), nameof(ProfileCourseItemDto.PurchasedAt))
            .SelectExpression(EpisodeCountColumn, nameof(ProfileCourseItemDto.EpisodeCount))
            .SelectExpression(CompletedEpisodesColumn, nameof(ProfileCourseItemDto.CompletedEpisodes))
            .SelectExpression(LastWatchedEpisodeColumn, nameof(ProfileCourseItemDto.LastEpisodeId))
            // The page is read by the shared paged query, which also counts the rows; the sort is the
            // same newest-purchase-first order the whole list used to be read in.
            .Sortable(x => x.PurchasedAt)
            .TieBreakBy(x => x.CourseId)
            .GetPagedAsync<ProfileCourseItemDto>(
                dataSource,
                new QueryRequest
                {
                    Page = page,
                    Take = pageSize,
                    SortBy = nameof(UserCourse.PurchasedAt),
                    Sort = SortType.Desc,
                },
                nameof(UserCourse.PurchasedAt),
                ct);

    public Task<PagedResult<ProfileFavoriteItemDto>> GetFavoritesAsync(
        UserId userId,
        int page,
        int pageSize,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<FavoriteCourse>.Create($"{interactions}.FavoriteCourses", x => x.UserId)
            .Join<CourseEntity>($"{catalog}.Courses", fc => fc.CourseId, c => c.Id, CourseAlias)
            .Builder
            .Where(x => x.UserId, userId.Value)
            .WhereFrom<CourseEntity>(c => c.IsDeleted, false)
            .ClearSelect()
            .SelectExpression(DapperFluentQueryBuilder<FavoriteCourse>.RootColumn(nameof(FavoriteCourse.CourseId)), nameof(ProfileFavoriteItemDto.CourseId))
            .SelectExpression($"{Quote(CourseAlias, nameof(CourseEntity.Name))}", nameof(ProfileFavoriteItemDto.Name))
            .SelectExpression($"{Quote(CourseAlias, nameof(CourseEntity.Slug))}", nameof(ProfileFavoriteItemDto.Slug))
            .SelectExpression(ImageUrlColumn, nameof(ProfileFavoriteItemDto.ImageUrl))
            .SelectExpression(InstructorNameColumn, nameof(ProfileFavoriteItemDto.InstructorName))
            .SelectExpression(CategoryNameColumn, nameof(ProfileFavoriteItemDto.CategoryName))
            .SelectExpression($"{Quote(CourseAlias, nameof(CourseEntity.Price))}", nameof(ProfileFavoriteItemDto.Price))
            .SelectExpression(FinalPriceColumn, nameof(ProfileFavoriteItemDto.FinalPrice))
            .Sortable(x => x.CreatedAt)
            .TieBreakBy(x => x.CourseId)
            .GetPagedAsync<ProfileFavoriteItemDto>(
                dataSource,
                new QueryRequest
                {
                    Page = page,
                    Take = pageSize,
                    SortBy = nameof(FavoriteCourse.CreatedAt),
                    Sort = SortType.Desc,
                },
                nameof(FavoriteCourse.CreatedAt),
                ct);

    public Task<IReadOnlyList<ProfilePaymentItemDto>> GetPaymentsAsync(
        UserId userId,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<Payment>.Create($"{commerce}.Payments", x => x.Id)
            .Join<OrderEntity>($"{commerce}.Orders", p => p.OrderId, o => o.Id, OrderAlias)
            .Builder
            .WhereFrom<OrderEntity>(o => o.UserId, userId.Value)
            .WhereFrom<OrderEntity>(o => o.IsDeleted, false)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.OrderId)
            // The invoice number is a per-order lookup, so a subquery keeps one payment one row even
            // if an order ever carries more than one invoice.
            .SelectExpression(
                $"(SELECT inv.\"InvoiceNumber\" FROM {commerce}.\"Invoices\" inv WHERE inv.\"OrderId\" = {Quote(OrderAlias, nameof(OrderEntity.Id))} AND inv.\"IsDeleted\" = FALSE LIMIT 1)",
                nameof(ProfilePaymentItemDto.InvoiceNumber))
            .Select(x => x.Amount)
            .SelectExpression($"{DapperFluentQueryBuilder<Payment>.RootColumn(nameof(Payment.PaymentMethod))}", nameof(ProfilePaymentItemDto.PaymentMethod))
            .SelectExpression($"{DapperFluentQueryBuilder<Payment>.RootColumn(nameof(Payment.Status))}", nameof(ProfilePaymentItemDto.Status))
            .Select(x => x.TrackingNumber)
            .Select(x => x.PaidAt)
            .Select(x => x.CreatedAt)
            // The invoice the row opens is the same lookup the number above came from, so the link and
            // the number always describe one invoice.
            .SelectExpression(
                $"(SELECT inv.\"Id\" FROM {commerce}.\"Invoices\" inv WHERE inv.\"OrderId\" = {Quote(OrderAlias, nameof(OrderEntity.Id))} AND inv.\"IsDeleted\" = FALSE LIMIT 1)",
                nameof(ProfilePaymentItemDto.InvoiceId))
            .OrderBy(x => x.CreatedAt, descending: true)
            .GetAllAsync<ProfilePaymentItemDto>(dataSource, ct);

    public Task<IReadOnlyList<ProfileInvoiceItemDto>> GetInvoicesAsync(
        UserId userId,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<Invoice>.Create($"{commerce}.Invoices", x => x.Id)
            .Where(x => x.UserId, userId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.InvoiceNumber)
            .Select(x => x.InvoiceDate)
            .Select(x => x.FinalAmount)
            .SelectExpression($"{DapperFluentQueryBuilder<Invoice>.RootColumn(nameof(Invoice.PaymentStatus))}", nameof(ProfileInvoiceItemDto.PaymentStatus))
            .OrderBy(x => x.InvoiceDate, descending: true)
            .GetAllAsync<ProfileInvoiceItemDto>(dataSource, ct);

    public async Task<ProfileInvoiceDetailsDto?> GetInvoiceAsync(
        UserId userId,
        InvoiceId invoiceId,
        CancellationToken ct = default)
    {
        // The account id is part of the condition, so an invoice number that belongs to someone else
        // reads nothing rather than being hidden after the fact.
        var header = await DapperFluentQueryBuilder<Invoice>.Create($"{commerce}.Invoices", x => x.Id)
            .Where(x => x.Id, invoiceId.Value)
            .Where(x => x.UserId, userId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.InvoiceNumber)
            .Select(x => x.InvoiceDate)
            .Select(x => x.OrderId)
            // The gateway and its reference live on the payment of the invoice, so they are read as
            // a lookup instead of a join that could duplicate the header row.
            .SelectExpression(
                $"(SELECT pm.\"PaymentMethod\" FROM {commerce}.\"Payments\" pm WHERE pm.\"Id\" = {DapperFluentQueryBuilder<Invoice>.RootColumn(nameof(Invoice.PaymentId))} LIMIT 1)",
                nameof(ProfileInvoiceDetailsDto.PaymentMethod))
            .SelectExpression(
                $"(SELECT pm.\"TrackingNumber\" FROM {commerce}.\"Payments\" pm WHERE pm.\"Id\" = {DapperFluentQueryBuilder<Invoice>.RootColumn(nameof(Invoice.PaymentId))} LIMIT 1)",
                nameof(ProfileInvoiceDetailsDto.TrackingNumber))
            .Select(x => x.CustomerName)
            .Select(x => x.CustomerPhone)
            .Select(x => x.CustomerEmail)
            .Select(x => x.Subtotal)
            .Select(x => x.Discount)
            .Select(x => x.CouponCode)
            .Select(x => x.CouponDiscount)
            .Select(x => x.Tax)
            .Select(x => x.FinalAmount)
            .SelectExpression($"{DapperFluentQueryBuilder<Invoice>.RootColumn(nameof(Invoice.PaymentStatus))}", InvoiceStatusColumn)
            .Limit(1)
            .GetFirstOrDefaultAsync<InvoiceHeaderRow>(dataSource, ct);

        if (header is null)
            return null;

        // Only the columns the line record declares are read, in its order: the table also carries its
        // own id and audit columns, and Dapper matches a positional record by constructor signature.
        var items = await DapperFluentQueryBuilder<InvoiceItem>.Create($"{commerce}.InvoiceItems", x => x.InvoiceId)
            .Where(x => x.InvoiceId, invoiceId.Value)
            .ClearSelect()
            .Select(x => x.ProductName)
            .Select(x => x.Quantity)
            .Select(x => x.UnitPrice)
            .Select(x => x.Discount)
            .Select(x => x.TotalPrice)
            .OrderBy(x => x.CreatedAt)
            .GetAllAsync<ProfileInvoiceLineDto>(dataSource, ct);

        return new ProfileInvoiceDetailsDto(
            header.Id,
            header.InvoiceNumber,
            header.InvoiceDate,
            header.OrderId,
            header.PaymentMethod,
            header.TrackingNumber,
            header.CustomerName,
            header.CustomerPhone,
            header.CustomerEmail,
            header.Subtotal,
            header.Discount,
            header.CouponCode,
            header.CouponDiscount,
            header.Tax,
            header.FinalAmount,
            header.PaymentStatus,
            items);
    }

    /// <summary>Output name of the invoice payment state, read as its stored number.</summary>
    private const string InvoiceStatusColumn = nameof(ProfileInvoiceDetailsDto.PaymentStatus);

    /// <summary>Episodes of the course under alias <c>c</c> that this account has finished.</summary>
    /// <remarks>
    /// A row is finished when it carries a completion stamp, or when its last position sits within
    /// three seconds of the episode's end: a viewing recorded before the completion threshold existed
    /// still counts, so the course percentage never stays empty on an episode the account watched to
    /// the end (s7.7.4.1).
    /// </remarks>
    private const string CompletedEpisodesColumn = $"""
        (SELECT count(*)::int FROM {learning}."UserEpisodeProgresses" up
         JOIN {catalog}."Episodes" we ON we."Id" = up."EpisodeId" AND we."IsDeleted" = FALSE
         JOIN {catalog}."CourseSections" ws ON ws."Id" = we."SectionId"
         WHERE up."UserId" = t0."UserId" AND ws."CourseId" = c."Id"
           AND (up."CompletedAt" IS NOT NULL
                OR (COALESCE(EXTRACT(EPOCH FROM we."Duration"), 0) > 0
                    AND COALESCE(EXTRACT(EPOCH FROM up."LastWatchedPosition"), 0)
                        >= COALESCE(EXTRACT(EPOCH FROM we."Duration"), 0) - 3)))
        """;

    /// <summary>
    /// The episode of the course under alias <c>c</c> that this account touched most recently, or null
    /// when it has not opened one. «ادامه یادگیری» resumes here (s4.7.3).
    /// </summary>
    private const string LastWatchedEpisodeColumn = $"""
        (SELECT up."EpisodeId" FROM {learning}."UserEpisodeProgresses" up
         JOIN {catalog}."Episodes" le ON le."Id" = up."EpisodeId" AND le."IsDeleted" = FALSE
         JOIN {catalog}."CourseSections" ls ON ls."Id" = le."SectionId"
         WHERE up."UserId" = t0."UserId" AND ls."CourseId" = c."Id" AND up."LastWatchedAt" IS NOT NULL
         ORDER BY up."LastWatchedAt" DESC LIMIT 1)
        """;

    /// <summary>Quotes one column of a table alias, so a select expression can name it.</summary>
    /// <param name="alias">Alias the table was joined under.</param>
    /// <param name="column">Property name of that table.</param>
    private static string Quote(string alias, string column) => $"\"{alias}\".\"{column}\"";

    /// <summary>The header row of an invoice, read before its lines.</summary>
    private sealed record InvoiceHeaderRow(
        Guid Id,
        string InvoiceNumber,
        DateTime InvoiceDate,
        Guid OrderId,
        int? PaymentMethod,
        string? TrackingNumber,
        string? CustomerName,
        string? CustomerPhone,
        string? CustomerEmail,
        decimal Subtotal,
        decimal Discount,
        string? CouponCode,
        decimal CouponDiscount,
        decimal Tax,
        decimal FinalAmount,
        int PaymentStatus);
}

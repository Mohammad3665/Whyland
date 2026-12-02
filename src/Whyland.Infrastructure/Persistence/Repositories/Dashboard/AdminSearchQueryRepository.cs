using System.Globalization;
using Whyland.Application.Features.Admin.BlogPosts;
using Whyland.Application.Features.Admin.Courses;
using Whyland.Application.Features.Admin.InstructorProfiles;
using Whyland.Application.Features.Profile;
using Whyland.Domain.Model.Dashboard.Repositories;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Admin.Search;
using Whyland.Shared.Text;

using BlogCategoryEntity = Whyland.Domain.Model.Blog.BlogCategory.Entities.BlogCategory;
using BlogPostEntity = Whyland.Domain.Model.Blog.BlogPost.Entities.BlogPost;
using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;
using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using InstructorProfileEntity = Whyland.Domain.Model.Identity.InstructorProfile.Entities.InstructorProfile;
using InvoiceEntity = Whyland.Domain.Model.Commerce.Invoice.Entities.Invoice;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Infrastructure.Persistence.Repositories.Dashboard;

/// <summary>
/// Dapper-backed read repository performing permission-filtered multi-entity keyword search
/// for the admin panel header using <see cref="DapperFluentQueryBuilder{TEntity}"/> and
/// <see cref="DapperSqlBatch"/>.
/// </summary>
/// <remarks>
/// Executes only the query builders belonging to caller-permitted categories in a single database
/// round-trip and normalizes persisted relative media paths via the feature image stores.
/// </remarks>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class AdminSearchQueryRepository(NpgsqlDataSource dataSource) : IAdminSearchQueryRepository
{
    #region Constants

    /// <summary>Database schema name for blog tables.</summary>
    private const string BlogSchema = SchemaConstants.Blog;

    /// <summary>Database schema name for catalog tables.</summary>
    private const string CatalogSchema = SchemaConstants.Catalog;

    /// <summary>Database schema name for commerce tables.</summary>
    private const string CommerceSchema = SchemaConstants.Commerce;

    /// <summary>Database schema name for identity tables.</summary>
    private const string IdentitySchema = SchemaConstants.Identity;

    /// <summary>SQL concatenation combining the root user's first and last name for free-text matching.</summary>
    private static readonly string RootUserFullNameExpression = $"""
        {DapperFluentQueryBuilder<UserEntity>.RootColumn(nameof(UserEntity.FirstName))} || ' ' || {DapperFluentQueryBuilder<UserEntity>.RootColumn(nameof(UserEntity.LastName))}
        """;

    /// <summary>SQL expression projecting the friendly order reference (<c>ORD-XXXXXXXX</c>).</summary>
    private static readonly string OrderNumberExpression = $"""
        'ORD-' || UPPER(LEFT({DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}::text, 8))
        """;

    #endregion

    #region Queries

    /// <summary>
    /// Searches every enabled entity category in a single batched database round-trip and returns
    /// non-empty groups with navigation targets and pre-filled filter parameters.
    /// </summary>
    /// <remarks>
    /// Normalizes Persian/Arabic numerals to ASCII Latin digits when matching code-, invoice-, coupon-,
    /// or phone-shaped search keywords while leaving localized Persian titles intact.
    /// </remarks>
    /// <param name="query">Trimmed search keyword entered by the user.</param>
    /// <param name="allowedCategories">Set of authorized and preference-enabled category keys.</param>
    /// <param name="limitPerCategory">Maximum records to read per category.</param>
    /// <param name="ct">A token to cancel the asynchronous database query.</param>
    /// <returns>Grouped search results ordered consistently across entity sections.</returns>
    public async Task<AdminGlobalSearchResultDto> SearchAsync(
        string query,
        IReadOnlySet<string> allowedCategories,
        int limitPerCategory,
        CancellationToken ct = default)
    {
        var trimmed = (query ?? string.Empty).Trim();
        if (trimmed.Length == 0 || allowedCategories.Count == 0)
            return new AdminGlobalSearchResultDto(trimmed, 0, []);

        var latin = Digits.ToLatin(trimmed);
        var accountSearchText = IsCodeOrPhoneLike(trimmed) ? latin : trimmed;

        var executed = new List<CategorySearchTask>();

        if (allowedCategories.Contains(AdminGlobalSearchCategoryKeys.Users))
            executed.Add(BuildUsersSearch(accountSearchText, limitPerCategory));

        if (allowedCategories.Contains(AdminGlobalSearchCategoryKeys.Instructors))
            executed.Add(BuildInstructorsSearch(accountSearchText, limitPerCategory));

        if (allowedCategories.Contains(AdminGlobalSearchCategoryKeys.Courses))
            executed.Add(BuildCoursesSearch(trimmed, limitPerCategory));

        if (allowedCategories.Contains(AdminGlobalSearchCategoryKeys.Orders))
            executed.Add(BuildOrdersSearch(latin, trimmed, limitPerCategory));

        if (allowedCategories.Contains(AdminGlobalSearchCategoryKeys.Invoices))
            executed.Add(BuildInvoicesSearch(accountSearchText, limitPerCategory));

        if (allowedCategories.Contains(AdminGlobalSearchCategoryKeys.Coupons))
            executed.Add(BuildCouponsSearch(latin, limitPerCategory));

        if (allowedCategories.Contains(AdminGlobalSearchCategoryKeys.Blogs))
            executed.Add(BuildBlogsSearch(trimmed, limitPerCategory));

        if (executed.Count == 0)
            return new AdminGlobalSearchResultDto(trimmed, 0, []);

        var builders = executed.Select(x => x.Builder).ToArray();

        return await DapperSqlBatch.RunAsync(
            dataSource,
            multi =>
            {
                var groups = new List<AdminGlobalSearchGroupDto>(executed.Count);
                var totalCount = 0;

                foreach (var item in executed)
                {
                    var matches = item.MapReader(multi);
                    if (matches.Count == 0)
                        continue;

                    totalCount += matches.Count;
                    groups.Add(new AdminGlobalSearchGroupDto(item.CategoryKey, item.CategoryTitle, matches));
                }

                return new AdminGlobalSearchResultDto(trimmed, totalCount, groups);
            },
            ct,
            builders);
    }

    #endregion

    #region Per-category query builders

    /// <summary>Builds the batched query and mapper for user accounts.</summary>
    /// <remarks>Matches across given name, family name, combined full name, e-mail, and normalized phone number.</remarks>
    /// <param name="searchText">Trimmed keyword (with Latin digits normalized for phone matching).</param>
    /// <param name="limit">Maximum matched user rows to retrieve.</param>
    /// <returns>Batch task descriptor pairing the query builder with its DTO mapper.</returns>
    private static CategorySearchTask BuildUsersSearch(string searchText, int limit)
    {
        var builder = DapperFluentQueryBuilder<UserEntity>.Create($"{IdentitySchema}.Users", x => x.Id)
            .LeftJoin<UserProfileEntity>($"{IdentitySchema}.UserProfiles", u => u.Id, p => p.UserId)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.FirstName)
            .Select(x => x.LastName)
            .Select(x => x.Email)
            .Select(x => x.PhoneNumber)
            .SelectFrom<UserProfileEntity>(p => p.Avatar)
            .Sortable(x => x.FirstName)
            .Sortable(x => x.LastName)
            .Sortable(x => x.Email)
            .Sortable(x => x.PhoneNumber)
            .SortableExpression(RootUserFullNameExpression, "FullName")
            .SearchColumns(
                searchText,
                nameof(UserEntity.FirstName),
                nameof(UserEntity.LastName),
                "FullName",
                nameof(UserEntity.Email),
                nameof(UserEntity.PhoneNumber))
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);

        return new CategorySearchTask(
            AdminGlobalSearchCategoryKeys.Users,
            "کاربران",
            builder,
            multi => multi.Read<UserSearchRow>()
                .Select(row =>
                {
                    var fullName = CombineName(row.FirstName, row.LastName);
                    var subtitle = JoinSubtitle(row.PhoneNumber, row.Email) ?? "حساب کاربری";
                    var searchTerm = !string.IsNullOrWhiteSpace(row.FirstName) ? row.FirstName.Trim() : fullName;

                    return new AdminGlobalSearchItemDto(
                        AdminGlobalSearchCategoryKeys.Users,
                        row.Id.ToString(),
                        fullName,
                        subtitle,
                        ProfileImageStore.ToPublicUrl(row.Avatar),
                        "ki-user",
                        "/Users/Index",
                        "FirstName",
                        searchTerm);
                })
                .ToList());
    }

    /// <summary>Builds the batched query and mapper for instructor profiles.</summary>
    /// <remarks>Joins <c>Identity.Users</c> so searches match specialization alongside account identity fields.</remarks>
    /// <param name="searchText">Trimmed keyword (with Latin digits normalized for phone matching).</param>
    /// <param name="limit">Maximum matched instructor records to retrieve.</param>
    /// <returns>Batch task descriptor pairing the query builder with its DTO mapper.</returns>
    private static CategorySearchTask BuildInstructorsSearch(string searchText, int limit)
    {
        var builder = DapperFluentQueryBuilder<InstructorProfileEntity>.Create($"{IdentitySchema}.InstructorProfiles", x => x.Id)
            .Join<UserEntity>($"{IdentitySchema}.Users", ip => ip.UserId, u => u.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.ProfileImage)
            .Select(x => x.Specialization)
            .SelectFrom<UserEntity>(u => u.FirstName)
            .SelectFrom<UserEntity>(u => u.LastName)
            .SelectFrom<UserEntity>(u => u.Email)
            .SelectFrom<UserEntity>(u => u.PhoneNumber)
            .Sortable(x => x.Specialization)
            .SortableFrom<UserEntity>(u => u.FirstName, "InstructorFirstName")
            .SortableFrom<UserEntity>(u => u.LastName, "InstructorLastName")
            .SortableFrom<UserEntity>(u => u.Email, "InstructorEmail")
            .SortableFrom<UserEntity>(u => u.PhoneNumber, "InstructorPhoneNumber")
            .SearchColumns(
                searchText,
                nameof(InstructorProfileEntity.Specialization),
                "InstructorFirstName",
                "InstructorLastName",
                "InstructorEmail",
                "InstructorPhoneNumber")
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);

        return new CategorySearchTask(
            AdminGlobalSearchCategoryKeys.Instructors,
            "مدرسین",
            builder,
            multi => multi.Read<InstructorSearchRow>()
                .Select(row =>
                {
                    var fullName = CombineName(row.FirstName, row.LastName);
                    var subtitle = !string.IsNullOrWhiteSpace(row.Specialization)
                        ? row.Specialization.Trim()
                        : JoinSubtitle(row.PhoneNumber, row.Email) ?? "پروفایل مدرس";
                    var searchTerm = !string.IsNullOrWhiteSpace(row.FirstName) ? row.FirstName.Trim() : fullName;

                    return new AdminGlobalSearchItemDto(
                        AdminGlobalSearchCategoryKeys.Instructors,
                        row.Id.ToString(),
                        fullName,
                        subtitle,
                        InstructorProfileImageStore.ToPublicUrl(row.ProfileImage),
                        "ki-teacher",
                        "/InstructorProfile/Index",
                        "FirstName",
                        searchTerm);
                })
                .ToList());
    }

    /// <summary>Builds the batched query and mapper for catalog courses.</summary>
    /// <remarks>Matches case-insensitively across Persian title, Latin title, and URL slug.</remarks>
    /// <param name="searchText">Trimmed search keyword.</param>
    /// <param name="limit">Maximum matched course records to retrieve.</param>
    /// <returns>Batch task descriptor pairing the query builder with its DTO mapper.</returns>
    private static CategorySearchTask BuildCoursesSearch(string searchText, int limit)
    {
        var builder = DapperFluentQueryBuilder<CourseEntity>.Create($"{CatalogSchema}.Courses", x => x.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.LatinName)
            .Select(x => x.Slug)
            .Select(x => x.MainImage)
            .Select(x => x.Price)
            .Sortable(x => x.Name)
            .Sortable(x => x.LatinName)
            .Sortable(x => x.Slug)
            .SearchColumns(
                searchText,
                nameof(CourseEntity.Name),
                nameof(CourseEntity.LatinName),
                nameof(CourseEntity.Slug))
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);

        return new CategorySearchTask(
            AdminGlobalSearchCategoryKeys.Courses,
            "دوره‌ها",
            builder,
            multi => multi.Read<CourseSearchRow>()
                .Select(row =>
                {
                    var priceText = row.Price is null ? "رایگان" : FormatToman(row.Price.Value);
                    var subtitle = JoinSubtitle(row.LatinName, priceText) ?? priceText;

                    return new AdminGlobalSearchItemDto(
                        AdminGlobalSearchCategoryKeys.Courses,
                        row.Id.ToString(CultureInfo.InvariantCulture),
                        row.Name,
                        subtitle,
                        CourseImageStore.ToPublicUrl(row.MainImage),
                        "ki-book",
                        "/Catalog/Courses/Index",
                        "Name",
                        row.Name);
                })
                .ToList());
    }

    /// <summary>Builds the batched query and mapper for customer orders.</summary>
    /// <remarks>Uses <paramref name="latinSearch"/> when the keyword looks like a code, phone, or <c>ORD-</c> reference.</remarks>
    /// <param name="latinSearch">Search keyword with Eastern digits converted to ASCII digits.</param>
    /// <param name="rawSearch">Original trimmed keyword preserving Persian characters.</param>
    /// <param name="limit">Maximum matched order records to retrieve.</param>
    /// <returns>Batch task descriptor pairing the query builder with its DTO mapper.</returns>
    private static CategorySearchTask BuildOrdersSearch(string latinSearch, string rawSearch, int limit)
    {
        var searchText = IsCodeOrPhoneLike(rawSearch) || rawSearch.StartsWith("ORD", StringComparison.OrdinalIgnoreCase)
            ? latinSearch
            : rawSearch;

        var builder = DapperFluentQueryBuilder<OrderEntity>.Create($"{CommerceSchema}.Orders", x => x.Id)
            .LeftJoin<UserEntity>($"{IdentitySchema}.Users", o => o.UserId, u => u.Id)
            .LeftJoin<CouponEntity>($"{CommerceSchema}.Coupons", o => o.CouponId, cp => cp.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.TotalAmount)
            .Select(x => x.Status)
            .SelectFrom<UserEntity>(u => u.FirstName)
            .SelectFrom<UserEntity>(u => u.LastName)
            .SelectFrom<UserEntity>(u => u.PhoneNumber)
            .SelectFrom<CouponEntity>(cp => cp.Code, nameof(OrderSearchRow.CouponCode))
            .SortableExpression(OrderNumberExpression, "OrderNumber")
            .SortableFrom<UserEntity>(u => u.FirstName, "OrderCustomerFirst")
            .SortableFrom<UserEntity>(u => u.LastName, "OrderCustomerLast")
            .SortableFrom<UserEntity>(u => u.PhoneNumber, "OrderCustomerPhone")
            .SortableFrom<CouponEntity>(cp => cp.Code, "OrderCouponCode")
            .SearchColumns(
                searchText,
                "OrderNumber",
                "OrderCustomerFirst",
                "OrderCustomerLast",
                "OrderCustomerPhone",
                "OrderCouponCode")
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);

        return new CategorySearchTask(
            AdminGlobalSearchCategoryKeys.Orders,
            "سفارش‌ها",
            builder,
            multi => multi.Read<OrderSearchRow>()
                .Select(row =>
                {
                    var orderNumber = $"ORD-{row.Id.ToString("N")[..8].ToUpperInvariant()}";
                    var customerName = CombineName(row.FirstName, row.LastName);
                    var hasCustomer = customerName != "—";
                    var subtitle = JoinSubtitle(hasCustomer ? customerName : null, FormatToman(row.TotalAmount), OrderStatusLabel(row.Status))
                        ?? FormatToman(row.TotalAmount);

                    return new AdminGlobalSearchItemDto(
                        AdminGlobalSearchCategoryKeys.Orders,
                        row.Id.ToString(),
                        orderNumber,
                        subtitle,
                        null,
                        "ki-basket",
                        "/Commerce/Orders/Index",
                        hasCustomer ? "CustomerName" : "Id",
                        hasCustomer ? customerName : row.Id.ToString(),
                        hasCustomer ? "Contains" : "Equals");
                })
                .ToList());
    }

    /// <summary>Builds the batched query and mapper for issued purchase invoices.</summary>
    /// <remarks>Searches invoice reference number, customer name, customer phone, and customer e-mail.</remarks>
    /// <param name="searchText">Trimmed keyword normalized for invoice and phone numbers when numeric.</param>
    /// <param name="limit">Maximum matched invoice records to retrieve.</param>
    /// <returns>Batch task descriptor pairing the query builder with its DTO mapper.</returns>
    private static CategorySearchTask BuildInvoicesSearch(string searchText, int limit)
    {
        var builder = DapperFluentQueryBuilder<InvoiceEntity>.Create($"{CommerceSchema}.Invoices", x => x.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.InvoiceNumber)
            .Select(x => x.CustomerName)
            .Select(x => x.FinalAmount)
            .Sortable(x => x.InvoiceNumber)
            .Sortable(x => x.CustomerName)
            .Sortable(x => x.CustomerPhone)
            .Sortable(x => x.CustomerEmail)
            .SearchColumns(
                searchText,
                nameof(InvoiceEntity.InvoiceNumber),
                nameof(InvoiceEntity.CustomerName),
                nameof(InvoiceEntity.CustomerPhone),
                nameof(InvoiceEntity.CustomerEmail))
            .OrderBy(x => x.InvoiceDate, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);

        return new CategorySearchTask(
            AdminGlobalSearchCategoryKeys.Invoices,
            "فاکتورها",
            builder,
            multi => multi.Read<InvoiceSearchRow>()
                .Select(row =>
                {
                    var subtitle = JoinSubtitle(row.CustomerName, FormatToman(row.FinalAmount)) ?? FormatToman(row.FinalAmount);

                    return new AdminGlobalSearchItemDto(
                        AdminGlobalSearchCategoryKeys.Invoices,
                        row.Id.ToString(),
                        row.InvoiceNumber,
                        subtitle,
                        null,
                        "ki-document",
                        "/Commerce/Invoices/Index",
                        "InvoiceNumber",
                        row.InvoiceNumber,
                        "Equals");
                })
                .ToList());
    }

    /// <summary>Builds the batched query and mapper for promotional coupons.</summary>
    /// <remarks>Uses ASCII-normalized input because coupon codes are stored using Latin alphanumerics.</remarks>
    /// <param name="latinSearch">Trimmed keyword with digits normalized to ASCII.</param>
    /// <param name="limit">Maximum matched coupon records to retrieve.</param>
    /// <returns>Batch task descriptor pairing the query builder with its DTO mapper.</returns>
    private static CategorySearchTask BuildCouponsSearch(string latinSearch, int limit)
    {
        var builder = DapperFluentQueryBuilder<CouponEntity>.Create($"{CommerceSchema}.Coupons", x => x.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Code)
            .Select(x => x.Type)
            .Select(x => x.Value)
            .Select(x => x.IsActive)
            .Sortable(x => x.Code)
            .SearchColumns(latinSearch, nameof(CouponEntity.Code))
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);

        return new CategorySearchTask(
            AdminGlobalSearchCategoryKeys.Coupons,
            "کدهای تخفیف",
            builder,
            multi => multi.Read<CouponSearchRow>()
                .Select(row =>
                {
                    var discountLabel = row.Type == (int)CouponType.Percentage
                        ? $"{Digits.ToPersian(decimal.Truncate(row.Value).ToString(CultureInfo.InvariantCulture))}٪ تخفیف"
                        : FormatToman(row.Value);
                    var activeLabel = row.IsActive ? "فعال" : "غیرفعال";
                    var subtitle = $"{discountLabel} · {activeLabel}";

                    return new AdminGlobalSearchItemDto(
                        AdminGlobalSearchCategoryKeys.Coupons,
                        row.Id.ToString(),
                        row.Code,
                        subtitle,
                        null,
                        "ki-discount",
                        "/Commerce/Coupons/Index",
                        "Code",
                        row.Code,
                        "Equals");
                })
                .ToList());
    }

    /// <summary>Builds the batched query and mapper for blog articles.</summary>
    /// <remarks>Left-joins <c>Blog.BlogCategories</c> to match category names alongside post titles and slugs.</remarks>
    /// <param name="searchText">Trimmed search keyword.</param>
    /// <param name="limit">Maximum matched blog post records to retrieve.</param>
    /// <returns>Batch task descriptor pairing the query builder with its DTO mapper.</returns>
    private static CategorySearchTask BuildBlogsSearch(string searchText, int limit)
    {
        var builder = DapperFluentQueryBuilder<BlogPostEntity>.Create($"{BlogSchema}.BlogPosts", x => x.Id)
            .LeftJoin<BlogCategoryEntity>($"{BlogSchema}.BlogCategories", p => p.CategoryId, c => c.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Title)
            .Select(x => x.Slug)
            .Select(x => x.Image)
            .SelectFrom<BlogCategoryEntity>(c => c.Name, nameof(BlogSearchRow.CategoryName))
            .Sortable(x => x.Title)
            .Sortable(x => x.Slug)
            .SortableFrom<BlogCategoryEntity>(c => c.Name, "BlogCategoryName")
            .SearchColumns(searchText, nameof(BlogPostEntity.Title), nameof(BlogPostEntity.Slug), "BlogCategoryName")
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);

        return new CategorySearchTask(
            AdminGlobalSearchCategoryKeys.Blogs,
            "مقالات",
            builder,
            multi => multi.Read<BlogSearchRow>()
                .Select(row =>
                {
                    var subtitle = JoinSubtitle(row.CategoryName, row.Slug) ?? row.Slug;

                    return new AdminGlobalSearchItemDto(
                        AdminGlobalSearchCategoryKeys.Blogs,
                        row.Id.ToString(CultureInfo.InvariantCulture),
                        row.Title,
                        subtitle,
                        BlogPostImageStore.ToPublicUrl(row.Image),
                        "ki-notepad",
                        "/Blog/BlogPosts/Index",
                        "Title",
                        row.Title);
                })
                .ToList());
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Determines whether the input looks like a numeric/code value (phone, invoice number, coupon)
    /// so Persian/Arabic digits can be normalized to ASCII before <c>ILIKE</c> matching.
    /// </summary>
    /// <remarks>Prevents unintended ASCII conversion for ordinary descriptive Persian words.</remarks>
    /// <param name="input">Raw search text entered by the operator.</param>
    /// <returns><see langword="true"/> when at least one digit is present; otherwise <see langword="false"/>.</returns>
    private static bool IsCodeOrPhoneLike(string input)
        => Digits.ContainsEasternDigits(input) || input.Any(char.IsAsciiDigit);

    /// <summary>
    /// Combines first and last names, returning <c>«—»</c> when both are empty.
    /// </summary>
    /// <param name="firstName">Optional given name.</param>
    /// <param name="lastName">Optional family name.</param>
    /// <returns>Trimmed full name or an em-dash placeholder.</returns>
    private static string CombineName(string? firstName, string? lastName)
    {
        var combined = $"{firstName} {lastName}".Trim();
        return string.IsNullOrEmpty(combined) ? "—" : combined;
    }

    /// <summary>
    /// Joins non-empty metadata parts using a middle-dot separator for clean dropdown subtitles.
    /// </summary>
    /// <param name="parts">Candidate metadata fragments to display.</param>
    /// <returns>Joined metadata line, or <see langword="null"/> when every part is blank.</returns>
    private static string? JoinSubtitle(params string?[] parts)
    {
        var clean = parts.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()).ToList();
        return clean.Count == 0 ? null : string.Join(" · ", clean);
    }

    /// <summary>
    /// Formats a Toman currency value with thousands grouping and Persian numerals.
    /// </summary>
    /// <param name="amount">Currency amount in Toman.</param>
    /// <returns>Formatted Persian price label ending with «تومان».</returns>
    private static string FormatToman(decimal amount)
        => $"{Digits.ToPersian(decimal.Truncate(amount).ToString("N0", CultureInfo.InvariantCulture))} تومان";

    /// <summary>
    /// Maps a persisted <see cref="OrderStatus"/> numeric value to a short Persian status label.
    /// </summary>
    /// <param name="statusValue">Numeric integer matching <see cref="OrderStatus"/>.</param>
    /// <returns>Localized Persian order status text.</returns>
    private static string OrderStatusLabel(int statusValue) => (OrderStatus)statusValue switch
    {
        OrderStatus.Paid => "پرداخت‌شده",
        OrderStatus.Pending => "در انتظار",
        OrderStatus.Cancelled => "لغوشده",
        OrderStatus.Failed => "ناموفق",
        _ => "نامشخص",
    };

    #endregion

    #region Internal descriptors and rows

    /// <summary>Binds one query builder to its result reader and category metadata inside a batch.</summary>
    /// <param name="CategoryKey">Canonical category identifier from <see cref="AdminGlobalSearchCategoryKeys"/>.</param>
    /// <param name="CategoryTitle">Localized Persian category heading.</param>
    /// <param name="Builder">Fluent Dapper query builder queued into <see cref="DapperSqlBatch"/>.</param>
    /// <param name="MapReader">Delegate reading the query's result set from the batch grid reader.</param>
    private sealed record CategorySearchTask(
        string CategoryKey,
        string CategoryTitle,
        IDapperFluentQueryBuilder Builder,
        Func<SqlMapper.GridReader, IReadOnlyList<AdminGlobalSearchItemDto>> MapReader);

    /// <summary>User projection row read from the batched multi-result response.</summary>
    /// <param name="Id">User identifier.</param>
    /// <param name="FirstName">Given name.</param>
    /// <param name="LastName">Family name.</param>
    /// <param name="Email">Account e-mail address.</param>
    /// <param name="PhoneNumber">Account phone number.</param>
    /// <param name="Avatar">Stored relative or rooted avatar path.</param>
    private sealed record UserSearchRow(
        Guid Id,
        string? FirstName,
        string? LastName,
        string? Email,
        string? PhoneNumber,
        string? Avatar);

    /// <summary>Instructor profile projection row joined with its account details.</summary>
    /// <param name="Id">Instructor profile identifier.</param>
    /// <param name="ProfileImage">Stored instructor photo path.</param>
    /// <param name="Specialization">Instructor specialty headline.</param>
    /// <param name="FirstName">Account given name.</param>
    /// <param name="LastName">Account family name.</param>
    /// <param name="Email">Account e-mail address.</param>
    /// <param name="PhoneNumber">Account phone number.</param>
    private sealed record InstructorSearchRow(
        Guid Id,
        string? ProfileImage,
        string? Specialization,
        string? FirstName,
        string? LastName,
        string? Email,
        string? PhoneNumber);

    /// <summary>Course projection row read from catalog search.</summary>
    /// <param name="Id">Course identifier.</param>
    /// <param name="Name">Persian course title.</param>
    /// <param name="LatinName">English/Latin course title.</param>
    /// <param name="Slug">Course URL slug.</param>
    /// <param name="MainImage">Stored cover thumbnail path.</param>
    /// <param name="Price">Optional price in Toman; <see langword="null"/> indicates a free course.</param>
    private sealed record CourseSearchRow(
        long Id,
        string Name,
        string LatinName,
        string Slug,
        string? MainImage,
        decimal? Price);

    /// <summary>Order projection row joined with buyer and coupon info.</summary>
    /// <param name="Id">Order identifier.</param>
    /// <param name="TotalAmount">Payable total amount in Toman.</param>
    /// <param name="Status">Numeric order status matching <see cref="OrderStatus"/>.</param>
    /// <param name="FirstName">Buyer given name.</param>
    /// <param name="LastName">Buyer family name.</param>
    /// <param name="PhoneNumber">Buyer phone number.</param>
    /// <param name="CouponCode">Applied coupon code, if any.</param>
    private sealed record OrderSearchRow(
        Guid Id,
        decimal TotalAmount,
        int Status,
        string? FirstName,
        string? LastName,
        string? PhoneNumber,
        string? CouponCode);

    /// <summary>Invoice projection row read from commerce invoices search.</summary>
    /// <param name="Id">Invoice identifier.</param>
    /// <param name="InvoiceNumber">Issued invoice reference number.</param>
    /// <param name="CustomerName">Billed customer display name.</param>
    /// <param name="FinalAmount">Final billed amount in Toman.</param>
    private sealed record InvoiceSearchRow(
        Guid Id,
        string InvoiceNumber,
        string CustomerName,
        decimal FinalAmount);

    /// <summary>Coupon projection row read from commerce coupons search.</summary>
    /// <param name="Id">Coupon identifier.</param>
    /// <param name="Code">Redeemable promotional code.</param>
    /// <param name="Type">Numeric coupon discount type.</param>
    /// <param name="Value">Discount percentage or fixed Toman amount.</param>
    /// <param name="IsActive">Whether the coupon is currently active.</param>
    private sealed record CouponSearchRow(
        Guid Id,
        string Code,
        int Type,
        decimal Value,
        bool IsActive);

    /// <summary>Blog post projection row joined with category name.</summary>
    /// <param name="Id">Article identifier.</param>
    /// <param name="Title">Article headline.</param>
    /// <param name="Slug">Article URL slug.</param>
    /// <param name="Image">Stored article cover image path.</param>
    /// <param name="CategoryName">Joined blog category display name.</param>
    private sealed record BlogSearchRow(
        long Id,
        string Title,
        string Slug,
        string? Image,
        string? CategoryName);

    #endregion
}

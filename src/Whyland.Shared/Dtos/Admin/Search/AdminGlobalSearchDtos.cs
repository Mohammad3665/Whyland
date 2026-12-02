namespace Whyland.Shared.Dtos.Admin.Search;

/// <summary>
/// Canonical category keys supported by the admin panel global header search.
/// </summary>
public static class AdminGlobalSearchCategoryKeys
{
    /// <summary>User accounts (<c>Permissions.Users.View</c>).</summary>
    public const string Users = "users";

    /// <summary>Instructor profiles (<c>Permissions.Users.View</c>).</summary>
    public const string Instructors = "instructors";

    /// <summary>Catalog courses (<c>Permissions.Courses.View</c>).</summary>
    public const string Courses = "courses";

    /// <summary>Customer orders (<c>Permissions.Orders.View</c>).</summary>
    public const string Orders = "orders";

    /// <summary>Issued purchase invoices (<c>Permissions.Invoices.View</c>).</summary>
    public const string Invoices = "invoices";

    /// <summary>Promotional discount coupons (<c>Permissions.Coupons.View</c>).</summary>
    public const string Coupons = "coupons";

    /// <summary>Published or draft blog articles (<c>Permissions.Blogs.View</c>).</summary>
    public const string Blogs = "blogs";
}

/// <summary>
/// Single matched record returned inside a grouped admin global search response.
/// </summary>
/// <param name="CategoryKey">Canonical category key matching <see cref="AdminGlobalSearchCategoryKeys"/>.</param>
/// <param name="EntityId">Stringified identifier passed to the target page's detail/edit modal opener.</param>
/// <param name="Title">Primary display line for the matched item.</param>
/// <param name="Subtitle">Secondary contextual line (e.g. e-mail, specialization, price, or status).</param>
/// <param name="ImageUrl">Optional public thumbnail or avatar URL; null renders <paramref name="IconClass"/> instead.</param>
/// <param name="IconClass">Metronic KeenIcon class name used when no thumbnail image is available.</param>
/// <param name="TargetPage">Admin Razor Page path without query parameters.</param>
/// <param name="SearchField">Server filter property pre-filled on the target DataTable picker.</param>
/// <param name="SearchTerm">Text value placed into the target table's filter picker.</param>
/// <param name="SearchOperator">Operator name applied to <paramref name="SearchField"/> (typically <c>Contains</c> or <c>Equals</c>).</param>
/// <param name="Url">Resolved navigation URL populated by the presentation layer, including search and modal parameters.</param>
public sealed record AdminGlobalSearchItemDto(
    string CategoryKey,
    string EntityId,
    string Title,
    string Subtitle,
    string? ImageUrl,
    string IconClass,
    string TargetPage,
    string SearchField,
    string SearchTerm,
    string SearchOperator = "Contains",
    string? Url = null);

/// <summary>
/// Category heading and matched items for one entity type in the global search dropdown.
/// </summary>
/// <param name="CategoryKey">Canonical category key.</param>
/// <param name="CategoryTitle">Localized Persian section title.</param>
/// <param name="Items">Top matched items belonging to this category.</param>
public sealed record AdminGlobalSearchGroupDto(
    string CategoryKey,
    string CategoryTitle,
    IReadOnlyList<AdminGlobalSearchItemDto> Items);

/// <summary>
/// Consolidated response payload returned by the admin global header search handler.
/// </summary>
/// <param name="Query">Normalized query string executed on the server.</param>
/// <param name="TotalCount">Total number of matched records across all returned groups.</param>
/// <param name="Groups">Non-empty grouped matches sorted by display order.</param>
public sealed record AdminGlobalSearchResultDto(
    string Query,
    int TotalCount,
    IReadOnlyList<AdminGlobalSearchGroupDto> Groups);

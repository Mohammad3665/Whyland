namespace Whyland.Shared.Dtos.Public.Search;

/// <summary>
/// Canonical search scopes supported by the public autocomplete search endpoint.
/// </summary>
public static class PublicSearchScopes
{
    /// <summary>Search across both published courses and published blog posts (used in the site header).</summary>
    public const string All = "all";

    /// <summary>Restrict autocomplete results to published courses only (used on the catalog page).</summary>
    public const string Courses = "courses";

    /// <summary>Restrict autocomplete results to published blog articles only (used on the blog page).</summary>
    public const string Blogs = "blogs";
}

/// <summary>
/// Lightweight published course projection rendered inside public search autocomplete dropdowns.
/// </summary>
/// <param name="Id">Unique course identifier.</param>
/// <param name="Name">Published Persian course title.</param>
/// <param name="Slug">URL slug targeting the public course detail page.</param>
/// <param name="ImageUrl">Resolved thumbnail URL, or <see langword="null"/> when no cover image is stored.</param>
/// <param name="CategoryNames">Comma-separated published category names assigned to the course.</param>
/// <param name="InstructorNames">Comma-separated instructor display names assigned to the course.</param>
/// <param name="EffectivePrice">Final payable price in Toman after discounts, or <see langword="null"/> when free.</param>
/// <param name="PriceText">Localized Toman price label or «رایگان» populated by the presentation layer.</param>
/// <param name="Url">Resolved public detail page URL populated by the presentation layer.</param>
public sealed record PublicSearchCourseItemDto(
    long Id,
    string Name,
    string Slug,
    string? ImageUrl,
    string? CategoryNames,
    string? InstructorNames,
    decimal? EffectivePrice,
    string PriceText = "",
    string Url = "");

/// <summary>
/// Lightweight published blog post projection rendered inside public search autocomplete dropdowns.
/// </summary>
/// <param name="Id">Unique blog post identifier.</param>
/// <param name="Title">Published article headline.</param>
/// <param name="Slug">URL slug targeting the public article detail page.</param>
/// <param name="ImageUrl">Resolved thumbnail URL, or <see langword="null"/> when no cover image is stored.</param>
/// <param name="CategoryName">Assigned blog category display name.</param>
/// <param name="CreatedAt">UTC publication/creation timestamp.</param>
/// <param name="PublishedDateText">Formatted Jalali publication date populated by the presentation layer.</param>
/// <param name="Url">Resolved public article URL populated by the presentation layer.</param>
public sealed record PublicSearchBlogItemDto(
    long Id,
    string Title,
    string Slug,
    string? ImageUrl,
    string CategoryName,
    DateTime CreatedAt,
    string PublishedDateText = "",
    string Url = "");

/// <summary>
/// Consolidated response payload returned by the public autocomplete search endpoint.
/// </summary>
/// <param name="Query">Trimmed query keyword entered by the visitor.</param>
/// <param name="Courses">Matching published courses (empty when omitted or no match found).</param>
/// <param name="BlogPosts">Matching published blog posts (empty when omitted or no match found).</param>
public sealed record PublicSearchResultDto(
    string Query,
    IReadOnlyList<PublicSearchCourseItemDto> Courses,
    IReadOnlyList<PublicSearchBlogItemDto> BlogPosts);

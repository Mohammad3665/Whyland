using Whyland.Application.Features.Public.Content.Queries.PublicSearch;
using Whyland.Shared.Dtos.Public.Search;
using Whyland.Web.Common.Formatting;

namespace Whyland.Web.Controllers;

/// <summary>
/// Public autocomplete search endpoints serving published courses and published blog articles.
/// </summary>
/// <remarks>
/// Powers both the header global search modal across the entire public site and the page-specific
/// search boxes on the course catalog and blog listing pages.
/// </remarks>
/// <param name="dispatcher">CQRS dispatcher used to execute <see cref="GetPublicSearchQuery"/>.</param>
[Route("search")]
public sealed class SearchController(IDispatcher dispatcher) : Controller
{
    #region Constants

    /// <summary>Maximum number of suggestions returned when searching a single content type.</summary>
    private const int SingleScopeLimit = 6;

    /// <summary>Maximum number of suggestions returned per section when searching courses and blogs together.</summary>
    private const int CombinedScopeLimit = 5;

    #endregion

    #region Actions

    /// <summary>
    /// Executes a live autocomplete search across published courses and/or published blog articles.
    /// </summary>
    /// <remarks>
    /// Resolves detail-page URLs, Toman/free price labels, and Jalali dates in the presentation layer
    /// so infrastructure repositories stay independent of MVC routing and formatting rules.
    /// </remarks>
    /// <param name="q">Search keyword entered by the visitor.</param>
    /// <param name="scope">Target scope (<c>all</c>, <c>courses</c>, or <c>blogs</c>).</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>JSON envelope containing hydrated course and blog post suggestions.</returns>
    [HttpGet("autocomplete")]
    public async Task<IActionResult> Autocomplete(
        [FromQuery] string? q,
        [FromQuery] string? scope,
        CancellationToken ct = default)
    {
        var normalizedScope = NormalizeScope(scope);
        var limit = normalizedScope == PublicSearchScopes.All
            ? CombinedScopeLimit
            : SingleScopeLimit;

        var result = await dispatcher.Send(
            new GetPublicSearchQuery(q ?? string.Empty, normalizedScope, limit),
            ct);

        if (result.IsFailure || result.Data is null)
        {
            return new JsonResult(new
            {
                isSuccess = false,
                message = result.Error.Description ?? "خطا در انجام جستجو."
            });
        }

        var hydrated = HydrateSuggestions(result.Data);
        return new JsonResult(new { isSuccess = true, data = hydrated });
    }

    #endregion

    #region Formatting helpers

    /// <summary>
    /// Normalizes the requested scope string into a valid <see cref="PublicSearchScopes"/> key.
    /// </summary>
    /// <param name="rawScope">Raw query-string scope parameter.</param>
    /// <returns>Canonical lowercase scope identifier defaulting to <see cref="PublicSearchScopes.All"/>.</returns>
    private static string NormalizeScope(string? rawScope) =>
        rawScope?.Trim().ToLowerInvariant() switch
        {
            PublicSearchScopes.Courses => PublicSearchScopes.Courses,
            PublicSearchScopes.Blogs => PublicSearchScopes.Blogs,
            _ => PublicSearchScopes.All
        };

    /// <summary>
    /// Populates navigable URLs, localized price labels, and Jalali publication dates on search results.
    /// </summary>
    /// <param name="source">Raw search response returned from the application layer.</param>
    /// <returns>Presentation-ready copy of <paramref name="source"/>.</returns>
    private PublicSearchResultDto HydrateSuggestions(PublicSearchResultDto source)
    {
        var courses = source.Courses.Count == 0
            ? source.Courses
            : source.Courses
                .Select(course => course with
                {
                    PriceText = FormatCoursePrice(course.EffectivePrice),
                    Url = BuildCourseUrl(course.Slug)
                })
                .ToArray();

        var blogPosts = source.BlogPosts.Count == 0
            ? source.BlogPosts
            : source.BlogPosts
                .Select(post => post with
                {
                    PublishedDateText = DisplayFormat.Jalali(post.CreatedAt),
                    Url = BuildBlogUrl(post.Slug)
                })
                .ToArray();

        return source with { Courses = courses, BlogPosts = blogPosts };
    }

    /// <summary>
    /// Formats a course's effective Toman price or renders «رایگان» when free.
    /// </summary>
    /// <param name="effectivePrice">Discounted course price in Toman, or <see langword="null"/> when free.</param>
    /// <returns>Formatted Persian price label.</returns>
    private static string FormatCoursePrice(decimal? effectivePrice)
        => effectivePrice is null or <= 0m
            ? "رایگان"
            : DisplayFormat.Toman(effectivePrice.Value);

    /// <summary>
    /// Generates the public route URL for a published course detail page.
    /// </summary>
    /// <param name="slug">Course URL slug.</param>
    /// <returns>Navigable course detail path.</returns>
    private string BuildCourseUrl(string slug)
        => Url.Action("Details", "Courses", new { slug }) ?? $"/courses/{Uri.EscapeDataString(slug)}";

    /// <summary>
    /// Generates the public route URL for a published blog article page.
    /// </summary>
    /// <param name="slug">Blog article URL slug.</param>
    /// <returns>Navigable blog detail path.</returns>
    private string BuildBlogUrl(string slug)
        => Url.Action("Details", "Blog", new { slug }) ?? $"/blog/{Uri.EscapeDataString(slug)}";

    #endregion
}

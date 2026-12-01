using Whyland.Application.Features.Public.Blog.Queries.GetBlogList;
using Whyland.Application.Features.Public.Blog.Queries.GetBlogPost;
using Whyland.Shared.Errors;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>
/// The public blog (s13.1.5): the listing with its category sidebar, its search box and its pager,
/// and one published article with the posts written around it.
/// </summary>
/// <param name="dispatcher">Sends the blog queries.</param>
[Route("blog")]
public sealed class BlogController(IDispatcher dispatcher) : Controller
{
    /// <summary>Renders the published posts filtered by the sidebar and the search box.</summary>
    /// <param name="page">The page to show; out-of-range numbers settle on the last real page.</param>
    /// <param name="search">Free text matched against the title, the excerpt and the body.</param>
    /// <param name="category">Category selected in the sidebar.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] int page = 1,
        [FromQuery] string? search = null,
        [FromQuery] long? category = null,
        CancellationToken ct = default)
    {
        var result = await dispatcher.Send(new GetBlogListQuery(page, search, category), ct);

        if (result.IsFailure || result.Data is not { } listing)
            return StatusCode(StatusCodes.Status500InternalServerError);

        return View(new BlogListViewModel
        {
            Listing = listing,
            Page = listing.Posts.Page,
            Search = search,
            CategoryId = category is > 0 ? category.Value : null,
        });
    }

    /// <summary>Renders one published article.</summary>
    /// <param name="slug">The URL segment of the post.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetBlogPostQuery(slug), ct);

        if (result.IsFailure || result.Data is not { } page)
            return result.Error?.Type == ErrorType.NotFound
                ? NotFound()
                : StatusCode(StatusCodes.Status500InternalServerError);

        return View(new BlogPostViewModel { Page = page });
    }
}

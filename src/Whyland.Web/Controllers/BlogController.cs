using Whyland.Application.Features.Public.Blog;
using Whyland.Application.Features.Public.Blog.Queries.GetBlogList;
using Whyland.Application.Features.Public.Blog.Queries.GetBlogPost;
using Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateBlogComment;
using Whyland.Application.Features.Public.Interactions.Comments.Commands.DeleteOwnComment;
using Whyland.Application.Features.Public.Interactions.Comments.Queries.GetBlogComments;
using Whyland.Shared.Errors;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>The public blog: the listing with its category sidebar, its search box and its pager, and one published article with the posts written around it and its comments.</summary>
/// <param name="dispatcher">Sends the blog queries and comment commands.</param>
/// <param name="currentUser">Supplies the signed-in user id, or null for an anonymous visitor.</param>
[Route("blog")]
public sealed class BlogController(IDispatcher dispatcher, ICurrentUserService currentUser) : Controller
{
    /// <summary>Renders the published posts filtered by the sidebar, sort picker and the search box.</summary>
    /// <param name="page">The page to show; out-of-range numbers settle on the last real page.</param>
    /// <param name="search">Free text matched against the title, the excerpt and the body.</param>
    /// <param name="category">Category selected in the sidebar.</param>
    /// <param name="sort">Sort order: <c>newest</c>, <c>popular</c> or <c>oldest</c>.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] int page = 1,
        [FromQuery] string? search = null,
        [FromQuery] long? category = null,
        [FromQuery] string? sort = null,
        CancellationToken ct = default)
    {
        var normalizedSort = PublicBlogOptions.NormalizeSort(sort);
        var result = await dispatcher.Send(new GetBlogListQuery(page, search, category, normalizedSort), ct);

        if (result.IsFailure || result.Data is not { } listing)
            return StatusCode(StatusCodes.Status500InternalServerError);

        return View(new BlogListViewModel
        {
            Listing = listing,
            Page = listing.Posts.Page,
            Search = search,
            Sort = normalizedSort,
            CategoryId = category is > 0 ? category.Value : null,
        });
    }

    /// <summary>Renders one published article along with its comment thread.</summary>
    /// <param name="slug">The URL segment of the post.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetBlogPostQuery(slug), ct);

        if (result.IsFailure || result.Data is not { } page)
            return result.Error?.Type == ErrorType.NotFound
                ? NotFound()
                : StatusCode(StatusCodes.Status500InternalServerError);

        var viewerId = currentUser.UserId;
        var comments = await dispatcher.Send(
            new GetBlogCommentsQuery(page.Post.Id, viewerId?.Value), ct);

        return View(new BlogPostViewModel
        {
            Page = page,
            Comments = comments.IsSuccess ? comments.Data : [],
            IsSignedIn = viewerId is not null,
        });
    }

    /// <summary>Writes a comment on the blog article, or a reply to one of its comments. The author always comes from the cookie; the form only carries the text and, for a reply, the parent comment.</summary>
    /// <param name="blogPostId">The blog post being commented on.</param>
    /// <param name="slug">The article page to return to.</param>
    /// <param name="body">The comment text.</param>
    /// <param name="parentId">The comment being answered, when this is a reply.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost("{blogPostId:long}/comments")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(
        long blogPostId,
        [FromForm] string slug,
        [FromForm] string body,
        [FromForm] long? parentId,
        CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return RedirectToAction(nameof(AccountController.Login), "Account");

        var result = await dispatcher.Send(
            new CreateBlogCommentCommand(blogPostId, userId.Value.Value, body, parentId), ct);

        if (result.IsFailure)
            TempData["BlogError"] = result.Error.Description;
        else
            TempData["BlogMessage"] = parentId is null
                ? "دیدگاه شما ثبت شد."
                : "پاسخ شما ثبت شد.";

        return RedirectToPostComments(slug);
    }

    /// <summary>Removes one of the signed-in account's own comments. The handler re-checks the ownership, so a crafted id cannot delete someone else's comment.</summary>
    /// <param name="blogPostId">The blog post the comment belongs to.</param>
    /// <param name="commentId">The comment to remove.</param>
    /// <param name="slug">The article page to return to.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost("{blogPostId:long}/comments/{commentId:long}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(
        long blogPostId,
        long commentId,
        [FromForm] string slug,
        CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return RedirectToAction(nameof(AccountController.Login), "Account");

        var result = await dispatcher.Send(
            new DeleteOwnCommentCommand(commentId, userId.Value.Value), ct);

        if (result.IsFailure)
            TempData["BlogError"] = result.Error.Description;
        else
            TempData["BlogMessage"] = "دیدگاه شما حذف شد.";

        return RedirectToPostComments(slug);
    }

    /// <summary>Redirects back to the article's comment section when the slug resolves.</summary>
    /// <param name="slug">The article URL slug carried by the form.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    private IActionResult RedirectToPostComments(string? slug)
    {
        var destination = !string.IsNullOrWhiteSpace(slug)
            ? Url.Action(nameof(Details), new { slug })
            : null;

        return destination is not null
            ? Redirect($"{destination}#comments")
            : RedirectToAction(nameof(Index));
    }
}

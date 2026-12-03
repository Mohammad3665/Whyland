using Whyland.Application.Features.Admin.BlogPosts.Queries.GetSummary;
using BlogPostIdentifier = Whyland.Domain.Model.Blog.BlogPost.Identifiers.BlogPostId;

namespace Whyland.Web.Areas.Admin.Pages.Blog.BlogPosts.Comments;

/// <summary>
/// «دیدگاه‌های مقاله» admin page: moderates comments belonging to one blog post.
/// Rows load server-side via ?handler=Rows, filterable fields via ?handler=Fields,
/// details via ?handler=Details and soft-deletion via ?handler=Delete.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks permission keys on write handlers.</param>
[HasPermission(Permissions.Comments.View)]
public class IndexModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService)
    : ScopedCommentListPageModel(dispatcher, authorizationService)
{
    /// <summary>Identifier of the blog post whose comments are being moderated.</summary>
    [BindProperty(SupportsGet = true)]
    public long BlogPostId { get; set; }

    /// <summary>Article title displayed in the page header and breadcrumbs.</summary>
    public string BlogPostTitle { get; private set; } = string.Empty;

    /// <summary>Article slug used for linking to the public article comment thread.</summary>
    public string BlogPostSlug { get; private set; } = string.Empty;

    /// <inheritdoc />
    protected override long? ScopedBlogPostId => BlogPostId;

    /// <summary>Resolves the article title and slug; returns 404 when the post does not exist.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (BlogPostId <= 0)
            return NotFound();

        var post = await Dispatcher.Send(
            new GetBlogPostSummaryQuery(BlogPostIdentifier.From(BlogPostId)),
            ct);
        if (!post.IsSuccess || post.Data is null)
            return NotFound();

        BlogPostTitle = post.Data.Title;
        BlogPostSlug = post.Data.Slug;
        return Page();
    }
}

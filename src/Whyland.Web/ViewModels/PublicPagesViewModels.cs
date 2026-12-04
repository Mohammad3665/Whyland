using System.Globalization;
using System.Text;

using Whyland.Shared.Dtos.Blog.PublicBlog;
using Whyland.Shared.Dtos.Content.Faq;
using Whyland.Shared.Dtos.Content.PublicHome;
using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Web.ViewModels;

/// <summary>Composes the query string of the public blog listing from one state, so the search box, the category sidebar and the pager all produce the same URL for the same filters.</summary>
public static class BlogUrl
{
    /// <summary>Builds the listing URL for one state.</summary>
    /// <param name="page">The page to link to.</param>
    /// <param name="search">Free text, when any.</param>
    /// <param name="categoryId">Selected category, when any.</param>
    /// <param name="sort">Sort key (<c>newest</c> is omitted for cleaner URLs).</param>
    /// <returns>The listing URL for the state.</returns>
    public static string Build(
        int page = 1,
        string? search = null,
        long? categoryId = null,
        string? sort = null)
    {
        var query = new StringBuilder();

        void Append(string key, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return;

            query.Append(query.Length == 0 ? '?' : '&');
            query.Append(key).Append('=').Append(Uri.EscapeDataString(value));
        }

        Append("page", page > 1 ? page.ToString(CultureInfo.InvariantCulture) : null);
        Append("search", search?.Trim());
        Append("category", categoryId?.ToString(CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(sort) && !string.Equals(sort.Trim(), "newest", StringComparison.OrdinalIgnoreCase))
            Append("sort", sort.Trim().ToLowerInvariant());

        return "/blog" + query;
    }
}

/// <summary>The public blog listing page: the page of posts plus the values the sidebar and the search box hold.</summary>
public sealed class BlogListViewModel
{
    /// <summary>The page of posts, the categories and the recent posts.</summary>
    public required PublicBlogListDto Listing { get; init; }

    /// <summary>The page currently shown.</summary>
    public int Page { get; init; } = 1;

    /// <summary>The free text currently searched for.</summary>
    public string? Search { get; init; }

    /// <summary>The selected sort key (<c>newest</c>, <c>popular</c> or <c>oldest</c>).</summary>
    public string Sort { get; init; } = "newest";

    /// <summary>The category selected in the sidebar, when any.</summary>
    public long? CategoryId { get; init; }

    /// <summary>The URL of one page of this exact listing.</summary>
    /// <param name="page">The page to link to.</param>
    /// <returns>The URL of the requested page of this listing.</returns>
    public string PageUrl(int page) => BlogUrl.Build(page, Search, CategoryId, Sort);

    /// <summary>The URL with a category selected.</summary>
    /// <param name="categoryId">The category to keep.</param>
    /// <returns>The URL with the category selected.</returns>
    public string CategoryUrl(long categoryId) => BlogUrl.Build(1, Search, categoryId, Sort);

    /// <summary>The URL with the category filter removed.</summary>
    /// <returns>The URL without the category filter.</returns>
    public string ClearCategoryUrl() => BlogUrl.Build(1, Search, sort: Sort);

    /// <summary>The URL of the unfiltered first page.</summary>
    /// <returns>The URL of the unfiltered first page.</returns>
    public string AllUrl() => BlogUrl.Build();
}

/// <summary>The category and recent-post sidebar both blog pages draw.</summary>
/// <param name="Categories">Categories that hold at least one published post.</param>
/// <param name="Recent">The newest posts.</param>
/// <param name="ActiveCategoryId">The category currently selected, when any.</param>
/// <param name="Search">Current search query preserved across category links.</param>
/// <param name="Sort">Current sort key preserved across category links.</param>
public sealed record BlogSidebarViewModel(
    IReadOnlyList<PublicBlogCategoryDto> Categories,
    IReadOnlyList<PublicBlogCardDto> Recent,
    long? ActiveCategoryId,
    string? Search = null,
    string? Sort = null);

/// <summary>The public blog post page.</summary>
public sealed class BlogPostViewModel
{
    /// <summary>The post, its neighbours and the sidebar.</summary>
    public required PublicBlogPageDto Page { get; init; }

    /// <summary>The post's comments, already ordered as a thread.</summary>
    public IReadOnlyList<PublicCommentThreadItemDto> Comments { get; init; } = [];

    /// <summary>Whether the viewer is signed in and may write replies or new comments.</summary>
    public bool IsSignedIn { get; init; }
}

/// <summary>Model for the shared public comment thread and submission form.</summary>
public sealed class CommentsSectionViewModel
{
    /// <summary>Identifier of the course or blog post being commented on.</summary>
    public required long TargetId { get; init; }

    /// <summary>Public URL slug of the target, carried back through form POSTs for redirects.</summary>
    public required string Slug { get; init; }

    /// <summary>Target kind label used in empty-state wording (e.g. «دوره» or «مقاله»).</summary>
    public required string TargetLabel { get; init; }

    /// <summary>MVC controller name handling <c>AddComment</c> and <c>DeleteComment</c> POST actions.</summary>
    public required string ControllerName { get; init; }

    /// <summary>Route parameter name bound on the controller actions (e.g. <c>courseId</c> or <c>blogPostId</c>).</summary>
    public required string RouteIdParam { get; init; }

    /// <summary>Whether a signed-in visitor is viewing the page.</summary>
    public required bool IsSignedIn { get; init; }

    /// <summary>Ordered thread comments returned by the query.</summary>
    public IReadOnlyList<PublicCommentThreadItemDto> Comments { get; init; } = [];
}

/// <summary>The landing page, with only the parts that come from the database.</summary>
public sealed class HomePageViewModel
{
    /// <summary>The featured courses and the latest articles.</summary>
    public required PublicHomePageDto Page { get; init; }
}

/// <summary>The public FAQ page.</summary>
public sealed class FaqPageViewModel
{
    /// <summary>The active FAQs in display order.</summary>
    public required IReadOnlyList<FaqPublicItemDto> Faqs { get; init; }
}

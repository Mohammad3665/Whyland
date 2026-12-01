using System.Globalization;
using System.Text;

using Whyland.Shared.Dtos.Blog.PublicBlog;
using Whyland.Shared.Dtos.Content.Faq;
using Whyland.Shared.Dtos.Content.PublicHome;

namespace Whyland.Web.ViewModels;

/// <summary>
/// Composes the query string of the public blog listing from one state, so the search box, the
/// category sidebar and the pager all produce the same URL for the same filters.
/// </summary>
public static class BlogUrl
{
    /// <summary>Builds the listing URL for one state.</summary>
    /// <param name="page">The page to link to.</param>
    /// <param name="search">Free text, when any.</param>
    /// <param name="categoryId">Selected category, when any.</param>
    public static string Build(int page = 1, string? search = null, long? categoryId = null)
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

    /// <summary>The category selected in the sidebar, when any.</summary>
    public long? CategoryId { get; init; }

    /// <summary>The URL of one page of this exact listing.</summary>
    /// <param name="page">The page to link to.</param>
    public string PageUrl(int page) => BlogUrl.Build(page, Search, CategoryId);

    /// <summary>The URL with a category selected.</summary>
    /// <param name="categoryId">The category to keep.</param>
    public string CategoryUrl(long categoryId) => BlogUrl.Build(1, Search, categoryId);

    /// <summary>The URL with the category filter removed.</summary>
    public string ClearCategoryUrl() => BlogUrl.Build(1, Search);

    /// <summary>The URL of the unfiltered first page.</summary>
    public string AllUrl() => BlogUrl.Build();
}

/// <summary>The category and recent-post sidebar both blog pages draw.</summary>
/// <param name="Categories">Categories that hold at least one published post.</param>
/// <param name="Recent">The newest posts.</param>
/// <param name="ActiveCategoryId">The category currently selected, when any.</param>
public sealed record BlogSidebarViewModel(
    IReadOnlyList<PublicBlogCategoryDto> Categories,
    IReadOnlyList<PublicBlogCardDto> Recent,
    long? ActiveCategoryId);

/// <summary>The public blog post page.</summary>
public sealed class BlogPostViewModel
{
    /// <summary>The post, its neighbours and the sidebar.</summary>
    public required PublicBlogPageDto Page { get; init; }
}

/// <summary>The landing page, with only the parts that come from the database.</summary>
public sealed class HomePageViewModel
{
    /// <summary>The category strip, the featured courses and the latest articles.</summary>
    public required PublicHomePageDto Page { get; init; }
}

/// <summary>The public FAQ page.</summary>
public sealed class FaqPageViewModel
{
    /// <summary>The active FAQs in display order.</summary>
    public required IReadOnlyList<FaqPublicItemDto> Faqs { get; init; }
}

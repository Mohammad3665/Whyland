using Whyland.Shared.Dtos.Blog.PublicBlog;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Blog.BlogPost.Repositories;

/// <summary>Read side of the public blog: published posts only, their categories and the posts written around one article.</summary>
/// <remarks>Every statement is limited to published, non-deleted rows.</remarks>
public interface IPublicBlogQueryRepository
{
    /// <summary>Returns one page of published posts under the requested criteria.</summary>
    /// <param name="page">One-based page number, already normalized.</param>
    /// <param name="pageSize">Rows per page, already normalized.</param>
    /// <param name="search">Free text matched against the title, the excerpt and the body.</param>
    /// <param name="categoryId">Optional category the post must belong to.</param>
    /// <param name="sort">Normalized sort key: <c>newest</c>, <c>popular</c> or <c>oldest</c>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One page of published posts matching the criteria.</returns>
    Task<PagedResult<PublicBlogCardDto>> GetListAsync(
        int page,
        int pageSize,
        string? search,
        long? categoryId,
        string? sort = null,
        CancellationToken ct = default);

    /// <summary>Returns the active categories that hold at least one published post.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The categories that have published posts.</returns>
    Task<IReadOnlyList<PublicBlogCategoryDto>> GetCategoriesAsync(CancellationToken ct = default);

    /// <summary>Returns the newest published posts, for the sidebar.</summary>
    /// <param name="count">How many posts to return.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The most recent published posts.</returns>
    Task<IReadOnlyList<PublicBlogCardDto>> GetRecentAsync(int count, CancellationToken ct = default);

    /// <summary>Returns one published post by its slug, or null when it is not public.</summary>
    /// <param name="slug">The URL segment of the post.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<PublicBlogPostDto?> GetBySlugAsync(string slug, CancellationToken ct = default);

    /// <summary>Returns the published posts written just before and just after one post.</summary>
    /// <param name="createdAt">Creation time of the post being read.</param>
    /// <param name="id">Identifier of the post being read, used to break a tie on the same instant.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The published post before and the one after the given post.</returns>
    Task<PublicBlogNeighboursDto> GetNeighboursAsync(
        DateTime createdAt,
        long id,
        CancellationToken ct = default);
}

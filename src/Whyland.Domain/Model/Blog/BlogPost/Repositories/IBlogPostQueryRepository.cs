using Whyland.Shared.Dtos.Blog.BlogPost;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Blog.BlogPost.Repositories;

/// <summary>Query-side repository for the BlogPost aggregate. Implemented with Dapper for lightweight, non-tracked reads.</summary>
public interface IBlogPostQueryRepository
{
    /// <summary>Returns one page of blog posts for the admin DataTables listing.</summary>
    /// <param name="filter">Pagination, ordering and search criteria.</param>
    /// <param name="conditions">
    /// Generic field/operator/value conditions from the filter picker, ANDed together. Each field
    /// name is resolved against the spec's column whitelist, so an unknown one is dropped instead
    /// of reaching the SQL.
    /// </param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One page of blog posts for the admin table.</returns>
    Task<DataTableResult<BlogPostListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);

    /// <summary>Returns one page of the posts that were soft-deleted — the trash list. The rows carry the same fields as the live listing plus the deletion stamp.</summary>
    /// <param name="filter">Pagination, ordering and search criteria.</param>
    /// <param name="conditions">Generic field/operator/value conditions, ANDed together.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One page of the soft-deleted posts in the trash list.</returns>
    Task<DataTableResult<BlogPostTrashItemDto>> GetDeletedForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);

    /// <summary>Returns the title and slug of one live blog post for scoped admin sub-pages, or null when missing.</summary>
    /// <param name="id">Blog post identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<BlogPostSummaryDto?> GetSummaryByIdAsync(BlogPostId id, CancellationToken ct = default);
}

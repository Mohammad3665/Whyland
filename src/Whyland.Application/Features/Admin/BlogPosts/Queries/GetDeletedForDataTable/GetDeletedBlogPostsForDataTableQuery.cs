using Whyland.Shared.Dtos.Blog.BlogPost;

namespace Whyland.Application.Features.Admin.BlogPosts.Queries.GetDeletedForDataTable;

/// <summary>
/// Query that returns one page of the soft-deleted blog posts — the «سطل اشغال» listing.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria sent by the table.</param>
/// <param name="Filters">Generic field/operator/value conditions built by the filter picker.</param>
public sealed record GetDeletedBlogPostsForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<DataTableResult<BlogPostTrashItemDto>>;

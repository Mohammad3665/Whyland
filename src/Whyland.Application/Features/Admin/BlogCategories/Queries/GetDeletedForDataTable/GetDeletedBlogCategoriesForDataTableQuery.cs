using Whyland.Shared.Dtos.Blog.BlogCategory;

namespace Whyland.Application.Features.Admin.BlogCategories.Queries.GetDeletedForDataTable;

/// <summary>
/// Query that returns one page of the soft-deleted blog categories — the «سطل اشغال» listing.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria sent by the table.</param>
/// <param name="Filters">Generic field/operator/value conditions built by the filter picker.</param>
public sealed record GetDeletedBlogCategoriesForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<DataTableResult<BlogCategoryTrashItemDto>>;

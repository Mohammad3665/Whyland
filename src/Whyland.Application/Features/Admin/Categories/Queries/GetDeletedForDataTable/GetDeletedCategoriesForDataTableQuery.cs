using Whyland.Shared.Dtos.Catalog.Category;

namespace Whyland.Application.Features.Admin.Categories.Queries.GetDeletedForDataTable;

/// <summary>
/// Query that returns one page of the soft-deleted categories — the «سطل اشغال» listing — driven by
/// the same filter and condition model the live listing uses.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria sent by the table.</param>
/// <param name="Filters">Generic field/operator/value conditions built by the filter picker.</param>
public sealed record GetDeletedCategoriesForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<DataTableResult<CategoryTrashItemDto>>;

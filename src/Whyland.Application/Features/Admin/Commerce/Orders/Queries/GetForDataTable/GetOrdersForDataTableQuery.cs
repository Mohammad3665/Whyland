namespace Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetForDataTable;

/// <summary>
/// Query that returns one page of orders for the admin DataTable listing (s7.1), driven by the
/// server-side <see cref="DataTableFilter"/> criteria.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria sent by the DataTable.</param>
/// <param name="Filters">Extra field/operator/value conditions, ANDed with the search.</param>
public sealed record GetOrdersForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<DataTableResult<AdminOrderListItemDto>>;

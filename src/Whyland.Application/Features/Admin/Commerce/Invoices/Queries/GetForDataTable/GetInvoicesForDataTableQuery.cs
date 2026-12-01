namespace Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetForDataTable;

/// <summary>
/// Query that returns one page of issued invoices for the admin DataTable listing (s8.3).
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria sent by the DataTable.</param>
/// <param name="Filters">Extra field/operator/value conditions, ANDed with the search.</param>
public sealed record GetInvoicesForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<DataTableResult<AdminInvoiceListItemDto>>;

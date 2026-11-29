namespace Whyland.Application.Features.Admin.Commerce.Payments.Queries.GetForDataTable;

/// <summary>
/// Query that returns one page of payment attempts for the admin DataTable listing (s8.1).
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria sent by the DataTable.</param>
/// <param name="Filters">Extra field/operator/value conditions, ANDed with the search.</param>
public sealed record GetPaymentsForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<DataTableResult<AdminPaymentListItemDto>>;

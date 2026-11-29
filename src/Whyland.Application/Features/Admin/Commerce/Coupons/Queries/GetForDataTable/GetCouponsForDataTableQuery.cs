namespace Whyland.Application.Features.Admin.Commerce.Coupons.Queries.GetForDataTable;

/// <summary>
/// Query that returns one page of coupons for the admin DataTable listing (s9.4.14), driven by the
/// server-side <see cref="DataTableFilter"/> criteria.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria sent by the DataTable.</param>
/// <param name="Filters">Extra field/operator/value conditions, ANDed with the search.</param>
public sealed record GetCouponsForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null) : IQuery<DataTableResult<CouponListItemDto>>;

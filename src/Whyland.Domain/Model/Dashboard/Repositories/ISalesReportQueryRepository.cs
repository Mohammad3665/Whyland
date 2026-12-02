using Whyland.Shared.Dtos.Admin.SalesReport;

namespace Whyland.Domain.Model.Dashboard.Repositories;

/// <summary>
/// Dapper-backed analytical repository supplying date-filtered sales, course revenue, coupon impact,
/// and payment gateway breakdown data for the admin Sales Report page.
/// </summary>
public interface ISalesReportQueryRepository
{
    /// <summary>
    /// Computes sales KPIs, Jalali timeline buckets, top courses, coupon performance, payment breakdown,
    /// and recent order rows for the inclusive date window [<paramref name="fromDate"/> .. <paramref name="toDate"/>].
    /// </summary>
    /// <remarks>
    /// Uses a single batched database round-trip constructed with <c>DapperFluentQueryBuilder</c>.
    /// </remarks>
    /// <param name="fromDate">Inclusive start calendar date in UTC.</param>
    /// <param name="toDate">Inclusive end calendar date in UTC.</param>
    /// <param name="paidOnlyInOrderTable">When <see langword="true"/>, limits the order ledger list/export to paid orders; KPIs still count all statuses.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Consolidated <see cref="AdminSalesReportDto"/> snapshot.</returns>
    Task<AdminSalesReportDto> GetReportAsync(
        DateOnly fromDate,
        DateOnly toDate,
        bool paidOnlyInOrderTable = false,
        CancellationToken ct = default);
}

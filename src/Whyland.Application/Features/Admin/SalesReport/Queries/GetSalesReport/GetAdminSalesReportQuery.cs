using Whyland.Shared.Dtos.Admin.SalesReport;

namespace Whyland.Application.Features.Admin.SalesReport.Queries.GetSalesReport;

/// <summary>
/// Query loading analytical sales metrics, Jalali revenue trends, top courses, coupon usage,
/// payment gateway splits, and order rows for a requested date range.
/// </summary>
/// <param name="FromDate">Optional inclusive start date; defaults to 30 days ending on <paramref name="ToDate"/>.</param>
/// <param name="ToDate">Optional inclusive end date; defaults to the current UTC date.</param>
/// <param name="PaidOnlyInOrderTable">Whether the order ledger list/CSV should show only paid orders.</param>
public sealed record GetAdminSalesReportQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    bool PaidOnlyInOrderTable = false) : IQuery<AdminSalesReportDto>;

using Whyland.Shared.Dtos.Admin.SalesReport;

namespace Whyland.Application.Features.Admin.SalesReport.Queries.GetSalesReport;

/// <summary>
/// Handles <see cref="GetAdminSalesReportQuery"/> by normalizing date bounds and delegating batched
/// sales analytics aggregation to <see cref="IUnitOfWork.SalesReportQueryRepository"/>.
/// </summary>
/// <remarks>
/// Ensures reversed date bounds are corrected automatically and caps maximum query spans to prevent
/// excessive memory usage over multi-year datasets.
/// </remarks>
/// <param name="unitOfWork">Unit of work exposing <see cref="IUnitOfWork.SalesReportQueryRepository"/>.</param>
/// <param name="timeProvider">Clock abstraction supplying the current UTC date default.</param>
public sealed class GetAdminSalesReportQueryHandler(
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IQueryHandler<GetAdminSalesReportQuery, AdminSalesReportDto>
{
    #region Constants

    /// <summary>Default reporting window length in days when no start date is specified.</summary>
    private const int DefaultRangeDays = 29;

    /// <summary>Maximum allowed span in days for a single sales report request.</summary>
    private const int MaxRangeDays = 730;

    #endregion

    #region Handling

    /// <summary>
    /// Normalizes the requested date range and retrieves the analytical sales report snapshot.
    /// </summary>
    /// <param name="query">Incoming query carrying optional date bounds and filter flags.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Complete sales report wrapped in a successful <see cref="Result{TData}"/>.</returns>
    public async Task<Result<AdminSalesReportDto>> Handle(
        GetAdminSalesReportQuery query,
        CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var toDate = query.ToDate ?? today;
        if (toDate > today)
            toDate = today;

        var fromDate = query.FromDate ?? toDate.AddDays(-DefaultRangeDays);

        if (fromDate > toDate)
            (fromDate, toDate) = (toDate, fromDate);

        if (toDate.DayNumber - fromDate.DayNumber > MaxRangeDays)
            fromDate = toDate.AddDays(-MaxRangeDays);

        return await unitOfWork.SalesReportQueryRepository.GetReportAsync(
            fromDate,
            toDate,
            query.PaidOnlyInOrderTable,
            ct);
    }

    #endregion
}

using Whyland.Shared.Dtos.Admin.Dashboard;

namespace Whyland.Domain.Model.Dashboard.Repositories;

/// <summary>
/// Dapper-backed read repository aggregating KPI counters, monthly revenue series, and recent
/// activity lists for the admin panel dashboard.
/// </summary>
public interface IAdminDashboardQueryRepository
{
    /// <summary>
    /// Reads all KPI counters, the trailing six-month Jalali revenue series, latest orders, and
    /// latest registered users relative to <paramref name="utcNow"/>.
    /// </summary>
    /// <param name="utcNow">Current UTC timestamp used as the baseline for rolling windows and Jalali month buckets.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>The populated <see cref="AdminDashboardDto"/> snapshot.</returns>
    Task<AdminDashboardDto> GetDashboardAsync(DateTime utcNow, CancellationToken ct = default);
}

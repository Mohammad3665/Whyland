using Whyland.Shared.Dtos.Admin.Dashboard;

namespace Whyland.Application.Features.Admin.Dashboard.Queries.GetAdminDashboard;

/// <summary>
/// Handles <see cref="GetAdminDashboardQuery"/> by reading the consolidated dashboard snapshot
/// from <see cref="IUnitOfWork.AdminDashboardQueryRepository"/>.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to the dashboard query repository.</param>
/// <param name="timeProvider">Time provider supplying current UTC time for rolling KPI and chart windows.</param>
public sealed class GetAdminDashboardQueryHandler(
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IQueryHandler<GetAdminDashboardQuery, AdminDashboardDto>
{
    /// <summary>
    /// Executes the dashboard read query and returns the populated dashboard payload.
    /// </summary>
    /// <param name="query">The dashboard query instance.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The <see cref="AdminDashboardDto"/> inside a successful result.</returns>
    public async Task<Result<AdminDashboardDto>> Handle(GetAdminDashboardQuery query, CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        return await unitOfWork.AdminDashboardQueryRepository.GetDashboardAsync(utcNow, ct);
    }
}

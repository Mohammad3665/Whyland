using Whyland.Shared.Dtos.Admin.Dashboard;

namespace Whyland.Application.Features.Admin.Dashboard.Queries.GetAdminDashboard;

/// <summary>
/// Query requesting the full admin dashboard overview metrics, six-month sales series,
/// and recent orders and users.
/// </summary>
public sealed record GetAdminDashboardQuery : IQuery<AdminDashboardDto>;

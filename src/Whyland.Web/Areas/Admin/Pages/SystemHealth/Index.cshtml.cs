using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Whyland.Application.Common.Authorization;

namespace Whyland.Web.Areas.Admin.Pages.SystemHealth;

/// <summary>
/// «سلامت سیستم» page: the same probes the orchestrator uses, rendered for the people on call.
/// </summary>
/// <remarks>
/// It exists because a 503 from a probe tells an operator that something is wrong but not what, and
/// reaching the JSON endpoint from a browser is not a workflow. The page runs the registered checks
/// on every load — nothing is cached, so what it shows is what a probe would see right now.
/// </remarks>
/// <param name="healthCheckService">Runs the registered probes.</param>
[HasPermission(Permissions.Dashboard.View)]
public class IndexModel(HealthCheckService healthCheckService) : PageModel
{
    /// <summary>The aggregated report the view renders, one row per check.</summary>
    public HealthReport Report { get; private set; } = new(new Dictionary<string, HealthReportEntry>(), TimeSpan.Zero);

    /// <summary>Runs every registered check and keeps the report for the view.</summary>
    /// <param name="ct">A token to cancel the checks when the operator leaves the page.</param>
    public async Task OnGetAsync(CancellationToken ct)
    {
        Report = await healthCheckService.CheckHealthAsync(ct);
    }

    /// <summary>Bootstrap badge class for one check status.</summary>
    /// <param name="status">The status of the check.</param>
    public static string BadgeClass(HealthStatus status) => status switch
    {
        HealthStatus.Healthy => "badge-light-success",
        HealthStatus.Degraded => "badge-light-warning",
        _ => "badge-light-danger",
    };

    /// <summary>Persian label for one check status.</summary>
    /// <param name="status">The status of the check.</param>
    public static string StatusLabel(HealthStatus status) => status switch
    {
        HealthStatus.Healthy => "سالم",
        HealthStatus.Degraded => "هشدار",
        _ => "ناسالم",
    };
}

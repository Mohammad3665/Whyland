using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Whyland.Application.Common.Observability;
using Prometheus;
using Whyland.Infrastructure.HealthChecks;
using Whyland.Web.Common.Options;

namespace Whyland.Web.Common.Extensions;

/// <summary>
/// The observability stack from s14: health probes, distributed traces and a metrics endpoint.
/// </summary>
/// <remarks>
/// Structured logging itself lives in the host (Serilog), because it must exist from the first line
/// of startup; this class adds the optional sinks and probes around it. All of them are switched by
/// the <c>Observability</c> configuration section, so running without the stack started stays quiet
/// instead of failing.
/// </remarks>
public static class ObservabilityExtensions
{
    /// <summary>
    /// Registers health probes and, when configured, trace export and the metrics endpoint.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    public static WebApplicationBuilder AddWhylandObservability(this WebApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection(ObservabilityOptions.SectionName);
        var options = section.Get<ObservabilityOptions>() ?? new ObservabilityOptions();

        builder.Services.Configure<ObservabilityOptions>(section);

        // Readiness is what the site cannot serve without: the database and the upload directory.
        // Redis is reported but not required to be ready — a cache it can lose, and a cart endpoint
        // that fails is still a site that browses. The liveness probe maps no checks at all.
        builder.Services
            .AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: ["ready", "database"])
            .AddCheck<StorageHealthCheck>("storage", tags: ["ready", "storage"])
            .AddCheck<RedisHealthCheck>("redis", tags: ["cache"]);

        var telemetry = builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(options.ServiceName));

        if (!string.IsNullOrWhiteSpace(options.OtlpEndpoint))
        {
            // Npgsql publishes its own ActivitySource, so database spans join the trace without an
            // extra instrumentation package. Redis has no first-party stable source, so cache calls
            // are observable through the health probe and request duration instead.
            telemetry.WithTracing(tracing =>
                tracing
                    .AddAspNetCoreInstrumentation(instrumentation => instrumentation.RecordException = true)
                    .AddHttpClientInstrumentation()
                    // The application's own spans: sign-in, registration and password flows today,
                    // order and payment operations once that slice exists (s14.3).
                    .AddSource(WhylandTelemetry.AuthSourceName)
                    .AddSource(WhylandTelemetry.PaymentSourceName)
                    // Npgsql publishes its own ActivitySource, so database spans join the trace without
                    // an extra instrumentation package.
                    .AddSource("Npgsql")
                    .AddOtlpExporter(exporter => exporter.Endpoint = new Uri(options.OtlpEndpoint)));

            // Metrics travel over the same OTLP connection; Alloy translates them into Prometheus'
            // remote-write format next to the scraped endpoint (s14.4). Runtime instrumentation is
            // what makes CPU, GC and thread-pool pressure visible, and the Npgsql meter reports the
            // connection pool. Redis publishes no meter, so cache behaviour shows up through the
            // health probe and request latency instead.
            telemetry.WithMetrics(metrics =>
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(WhylandTelemetry.MeterName)
                    .AddMeter("Npgsql")
                    .AddOtlpExporter(exporter => exporter.Endpoint = new Uri(options.OtlpEndpoint)));
        }

        return builder;
    }

    /// <summary>Collects HTTP metrics when the Prometheus endpoint is enabled.</summary>
    /// <param name="app">The application whose pipeline is being built.</param>
    public static WebApplication UseWhylandObservability(this WebApplication app)
    {
        if (PrometheusEnabled(app))
            app.UseHttpMetrics();

        return app;
    }

    /// <summary>
    /// Maps <c>/health</c>, <c>/health/live</c>, <c>/health/ready</c> and, when enabled,
    /// <c>/metrics</c>. The probes stay anonymous so a container orchestrator needs no credentials.
    /// </summary>
    /// <param name="app">The application whose endpoints are being mapped.</param>
    public static WebApplication MapWhylandOperationalEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = WriteHealthReportAsync });

        // Nothing but "the process answers" — a liveness probe must not fail because the database is
        // being migrated.
        app.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions { Predicate = _ => false });

        app.MapHealthChecks(
            "/health/ready",
            new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready"),
                ResponseWriter = WriteHealthReportAsync,
            });

        if (PrometheusEnabled(app))
            app.MapMetrics("/metrics");

        return app;
    }

    /// <summary>Reads the enabled flag from the already-bound options.</summary>
    /// <param name="app">The application holding the options.</param>
    private static bool PrometheusEnabled(WebApplication app) =>
        app.Services.GetRequiredService<IOptions<ObservabilityOptions>>().Value.EnablePrometheus;

    /// <summary>
    /// Writes a small JSON report instead of the default plain text, so a probe dashboard can read
    /// the status of each dependency without parsing prose.
    /// </summary>
    /// <param name="context">The probe request.</param>
    /// <param name="report">The aggregated result.</param>
    private static Task WriteHealthReportAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        return context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
            }),
        });
    }
}

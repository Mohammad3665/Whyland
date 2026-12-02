namespace Whyland.Web.Common.Options;

/// <summary>
/// Where the telemetry goes and what it is labelled with (s14.1, s2.9).
/// </summary>
/// <remarks>
/// Every sink is optional: with all of them empty the application runs with plain console logging and
/// no exporter, which is what a developer who has not started the observability stack needs. The
/// endpoints are configuration, never constants, so production can point at its own collectors.
/// </remarks>
public sealed class ObservabilityOptions
{
    /// <summary>Name of the configuration section these options bind to.</summary>
    public const string SectionName = "Observability";

    /// <summary>Service name attached to every trace and every log label.</summary>
    public string ServiceName { get; set; } = "Whyland.Web";

    /// <summary>
    /// OTLP/gRPC endpoint of the collector (e.g. <c>http://alloy:4317</c>). Traces and logs are only
    /// exported when this is set; the collector decides which backend each signal goes to, so the
    /// application never needs a Loki or Tempo address of its own.
    /// </summary>
    public string? OtlpEndpoint { get; set; }

    /// <summary>
    /// Whether <c>/metrics</c> is exposed for Prometheus to scrape. Off by default in production
    /// because the endpoint reveals traffic shape to anyone who can reach it.
    /// </summary>
    public bool EnablePrometheus { get; set; }

    /// <summary>
    /// Requests slower than this are logged at warning level, so a slow endpoint becomes visible in
    /// the log stream instead of only in a dashboard someone has to open (s14.4).
    /// </summary>
    public int SlowRequestThresholdMs { get; set; } = 1000;

    /// <summary>
    /// Base URL of the Grafana observability dashboard linked from the admin panel sidebar
    /// for traffic and course-view analytics.
    /// </summary>
    /// <remarks>
    /// Defaults to the local Docker Compose endpoint (<c>http://127.0.0.1:3000/</c>) and can be
    /// overridden per environment via <c>Observability:GrafanaUrl</c>.
    /// </remarks>
    public string GrafanaUrl { get; set; } = "http://127.0.0.1:3000/";
}

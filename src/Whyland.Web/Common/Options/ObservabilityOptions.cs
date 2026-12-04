namespace Whyland.Web.Common.Options;

/// <summary>Where the telemetry goes and what it is labelled with.</summary>
public sealed class ObservabilityOptions
{
    /// <summary>Name of the configuration section these options bind to.</summary>
    public const string SectionName = "Observability";

    /// <summary>Service name attached to every trace and every log label.</summary>
    public string ServiceName { get; set; } = "Whyland.Web";

    /// <summary>OTLP/gRPC endpoint of the collector (e.g.</summary>
    public string? OtlpEndpoint { get; set; }

    /// <summary>Whether <c>/metrics</c> is exposed for Prometheus to scrape. Off by default in production because the endpoint reveals traffic shape to anyone who can reach it.</summary>
    public bool EnablePrometheus { get; set; }

    /// <summary>Requests slower than this are logged at warning level, so a slow endpoint becomes visible in the log stream instead of only in a dashboard someone has to open.</summary>
    public int SlowRequestThresholdMs { get; set; } = 1000;

    /// <summary>Base URL of the Grafana observability dashboard linked from the admin panel sidebar for traffic and course-view analytics.</summary>
    public string GrafanaUrl { get; set; } = "http://127.0.0.1:3000/";
}

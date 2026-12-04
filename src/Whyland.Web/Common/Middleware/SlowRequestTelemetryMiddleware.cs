using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Whyland.Application.Common.Observability;
using Whyland.Web.Common.Options;

namespace Whyland.Web.Common.Middleware;

/// <summary>Measures incoming HTTP request duration and emits <c>whyland.slow.operations</c> with <c>source="http"</c> whenever a request exceeds <see cref="ObservabilityOptions.SlowRequestThresholdMs"/>.</summary>
/// <param name="next">The next middleware in the pipeline.</param>
/// <param name="options">Threshold configuration read from the <c>Observability</c> section.</param>
public sealed class SlowRequestTelemetryMiddleware(
    RequestDelegate next,
    IOptions<ObservabilityOptions> options)
{
    /// <summary>Times the downstream pipeline and records a slow HTTP metric if the threshold is crossed.</summary>
    /// <param name="context">The current request context.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        var started = Stopwatch.GetTimestamp();

        try
        {
            await next(context);
        }
        finally
        {
            var threshold = options.Value.SlowRequestThresholdMs;
            if (threshold > 0)
            {
                var elapsed = Stopwatch.GetElapsedTime(started);
                if (elapsed.TotalMilliseconds > threshold)
                {
                    var endpoint = context.GetEndpoint();
                    var pattern = endpoint is RouteEndpoint route
                        ? route.RoutePattern.RawText ?? route.DisplayName
                        : endpoint?.DisplayName;

                    var operation = string.IsNullOrWhiteSpace(pattern)
                        ? $"{context.Request.Method} unmatched"
                        : $"{context.Request.Method} {pattern}";

                    WhylandTelemetry.SlowOperation(operation, "http");
                }
            }
        }
    }
}

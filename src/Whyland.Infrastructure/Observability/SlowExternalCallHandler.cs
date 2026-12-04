using System.Diagnostics;
using Microsoft.Extensions.Options;
using Whyland.Application.Common.Observability;
using Whyland.Application.Common.Options;

namespace Whyland.Infrastructure.Observability;

/// <summary>Outbound <see cref="DelegatingHandler"/> that warns and emits <c>whyland.slow.operations</c> with <c>source="external"</c> when a downstream HTTP service call exceeds <see cref="PerformanceOptions.SlowExternalCallThresholdMs"/>.</summary>
/// <remarks>Only the method and destination host are recorded; paths, query strings and keys never leave the process.</remarks>
/// <param name="logger">Reports slow external HTTP calls.</param>
/// <param name="options">Threshold configuration read from <c>Observability</c>.</param>
public sealed class SlowExternalCallHandler(
    ILogger<SlowExternalCallHandler> logger,
    IOptions<PerformanceOptions> options) : DelegatingHandler
{
    /// <summary>Forwards the request and records slow calls once it finishes or times out.</summary>
    /// <param name="request">The request being forwarded.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The response from the wrapped handler.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();

        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            var threshold = options.Value.SlowExternalCallThresholdMs;
            if (threshold > 0)
            {
                var elapsed = Stopwatch.GetElapsedTime(started);
                if (elapsed.TotalMilliseconds > threshold)
                {
                    var host = request.RequestUri?.Host;
                    var operation = string.IsNullOrWhiteSpace(host)
                        ? request.Method.Method
                        : $"{request.Method.Method} {host}";

                    logger.LogWarning(
                        "🐢 [SLOW EXTERNAL] {ExternalOperation} took {ElapsedMilliseconds}ms, over the {ThresholdMilliseconds}ms threshold",
                        operation,
                        (long)elapsed.TotalMilliseconds,
                        threshold);

                    WhylandTelemetry.SlowOperation(operation, "external");
                }
            }
        }
    }
}

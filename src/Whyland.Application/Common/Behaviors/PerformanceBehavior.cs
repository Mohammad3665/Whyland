using System.Diagnostics;
using Microsoft.Extensions.Options;
using Whyland.Application.Common.Observability;
using Whyland.Application.Common.Options;

namespace Whyland.Application.Common.Behaviors;

/// <summary>
/// Measures every request that reaches a handler and reports the ones over the configured threshold
/// (s14.4.3).
/// </summary>
/// <remarks>
/// The logging behavior already writes the duration of each request, so this behavior deliberately
/// stays quiet for the normal case: it only speaks when an operation is slow, which is what an
/// operator alerts on. Kept separate from <see cref="LoggingBehavior{TRequest,TResponse}"/> so the
/// threshold, and the metric it feeds, can change without touching the request log.
/// </remarks>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
/// <param name="logger">The logger the warning is written to.</param>
/// <param name="options">The configured slow threshold.</param>
public sealed class PerformanceBehavior<TRequest, TResponse>(
    ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
    IOptions<PerformanceOptions> options)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    /// <summary>Runs the rest of the pipeline and reports the elapsed time when it crosses the threshold.</summary>
    /// <param name="request">The incoming request.</param>
    /// <param name="next">The next behavior or the handler.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The response produced further down the pipeline.</returns>
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();

        try
        {
            return await next();
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started);
            var threshold = options.Value.SlowHandlerThresholdMs;

            if (elapsed.TotalMilliseconds > threshold)
            {
                var requestName = typeof(TRequest).Name;

                logger.LogWarning(
                    "🐢 [SLOW] {RequestName} took {ElapsedMilliseconds}ms, over the {ThresholdMilliseconds}ms threshold",
                    requestName,
                    (long)elapsed.TotalMilliseconds,
                    threshold);

                // The duration itself is not a metric label: an unbounded value would multiply the
                // series. It is already on the warning line above and in the request's trace.
                WhylandTelemetry.SlowOperation(requestName, "handler");
            }
        }
    }
}

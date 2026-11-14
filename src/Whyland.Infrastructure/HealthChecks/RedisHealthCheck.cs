using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace Whyland.Infrastructure.HealthChecks;

/// <summary>
/// Readiness probe for Redis (s14).
/// </summary>
/// <remarks>
/// A PING is the cheapest proof that the connection is usable; the measured latency is reported so a
/// slow cache is visible before it starts timing requests out. The probe never opens its own
/// connection: it asks the multiplexer the application already shares.
/// </remarks>
/// <param name="connection">The shared Redis multiplexer.</param>
public sealed class RedisHealthCheck(IConnectionMultiplexer connection) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // A multiplexer that is reconnecting can hold a PING for the connect timeout; a probe must
            // answer quickly, because it also backs an admin page and a dashboard panel.
            var latency = await connection
                .GetDatabase()
                .PingAsync()
                .WaitAsync(TimeSpan.FromSeconds(2), cancellationToken);

            return HealthCheckResult.Healthy($"Redis answered PING in {latency.TotalMilliseconds:0} ms.");
        }
        catch (Exception exception)
        {
            // Redis is allowed to be down without taking the site down (the cache fails open), but
            // the readiness report must still say so.
            return HealthCheckResult.Unhealthy("Redis did not answer PING.", exception);
        }
    }
}

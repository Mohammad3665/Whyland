using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Whyland.Infrastructure.HealthChecks;

/// <summary>Readiness probe for PostgreSQL.</summary>
/// <param name="dataSource">The shared Npgsql data source.</param>
public sealed class PostgresHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            var answer = await command.ExecuteScalarAsync(cancellationToken);

            return Convert.ToInt32(answer) == 1
                ? HealthCheckResult.Healthy("PostgreSQL answered SELECT 1.")
                : HealthCheckResult.Unhealthy("PostgreSQL answered SELECT 1 with an unexpected value.");
        }
        catch (Exception exception)
        {
            // The description is what an operator reads in the probe output; the exception stays in
            // the result so the log carries its type and message.
            return HealthCheckResult.Unhealthy("PostgreSQL did not answer SELECT 1.", exception);
        }
    }
}

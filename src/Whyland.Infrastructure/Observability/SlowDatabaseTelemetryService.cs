using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Whyland.Application.Common.Observability;
using Whyland.Application.Common.Options;

namespace Whyland.Infrastructure.Observability;

/// <summary>
/// Subscribes once to the Npgsql <see cref="ActivitySource"/> so every slow SQL query — whether
/// executed by EF Core or by Dapper — is logged and counted under <c>source="database"</c> when it
/// crosses <see cref="PerformanceOptions.SlowDbQueryThresholdMs"/> (s14.4.3).
/// </summary>
/// <remarks>
/// Using Npgsql's shared <c>ActivitySource</c> observes both persistence paths in one place without
/// double-counting EF Core commands. Only a sanitized SQL verb + table summary is emitted so
/// parameter literals and unbounded SQL text stay out of Prometheus series and warning logs.
/// </remarks>
/// <param name="logger">Reports slow database commands.</param>
/// <param name="options">Threshold configuration read from <c>Observability</c>.</param>
public sealed partial class SlowDatabaseTelemetryService(
    ILogger<SlowDatabaseTelemetryService> logger,
    IOptions<PerformanceOptions> options) : IHostedService, IDisposable
{
    private const string NpgsqlActivitySourceName = "Npgsql";

    private ActivityListener? _listener;

    /// <summary>Registers the process-wide Npgsql listener at host startup.</summary>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => string.Equals(source.Name, NpgsqlActivitySourceName, StringComparison.Ordinal),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = OnActivityStopped,
        };

        ActivitySource.AddActivityListener(_listener);
        return Task.CompletedTask;
    }

    /// <summary>Detaches the listener on shutdown.</summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _listener?.Dispose();
        _listener = null;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _listener?.Dispose();
        _listener = null;
    }

    private void OnActivityStopped(Activity activity)
    {
        var threshold = options.Value.SlowDbQueryThresholdMs;
        if (threshold <= 0)
            return;

        var elapsedMs = activity.Duration.TotalMilliseconds;
        if (elapsedMs <= threshold)
            return;

        if (string.Equals(activity.OperationName, "PhysicalConnectionOpen", StringComparison.Ordinal))
            return;

        var rawStatement = activity.GetTagItem("db.query.text") as string
            ?? activity.GetTagItem("db.statement") as string;

        var summary = SummarizeSql(rawStatement, activity.DisplayName);

        logger.LogWarning(
            "🐢 [SLOW SQL] {SqlOperation} took {ElapsedMilliseconds}ms, over the {ThresholdMilliseconds}ms threshold",
            summary,
            (long)elapsedMs,
            threshold);

        WhylandTelemetry.SlowOperation(summary, "database");
    }

    /// <summary>Extracts a bounded verb + table label from raw SQL while stripping all literal values.</summary>
    internal static string SummarizeSql(string? statement, string? fallback)
    {
        if (!string.IsNullOrWhiteSpace(statement))
        {
            var verbMatch = VerbRegex().Match(statement);
            var verb = verbMatch.Success ? verbMatch.Groups["verb"].Value.ToUpperInvariant() : "SQL";

            var targetMatch = TargetTableRegex().Match(statement);
            if (targetMatch.Success)
            {
                var target = targetMatch.Groups["target"].Value;
                if (target.Length > 48)
                    target = target[..48];

                return $"{verb} {target}";
            }

            return verb;
        }

        if (!string.IsNullOrWhiteSpace(fallback))
        {
            return fallback.Length > 48 ? fallback[..48] : fallback;
        }

        return "db_command";
    }

    [GeneratedRegex(@"^\s*(?<verb>SELECT|INSERT|UPDATE|DELETE|MERGE|WITH|CALL|COPY)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VerbRegex();

    [GeneratedRegex(@"\b(?:FROM|INTO|UPDATE|JOIN)\s+(?<target>(?:""?[A-Za-z_][A-Za-z0-9_]*""?\.)?""?[A-Za-z_][A-Za-z0-9_]*""?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TargetTableRegex();
}

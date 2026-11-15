namespace Whyland.Infrastructure.Redis;

/// <summary>
/// Connection settings for the Redis instance behind carts and caching (s2.2.4, s2.9).
/// </summary>
/// <remarks>
/// Bound from the <c>Redis</c> configuration section; the value comes from configuration or the
/// environment and is never hard-coded (secrets do not belong in source control).
/// </remarks>
public sealed class RedisOptions
{
    /// <summary>Name of the configuration section these options bind to.</summary>
    public const string SectionName = "Redis";

    /// <summary>
    /// StackExchange.Redis connection string, e.g. <c>localhost:6379</c> or
    /// <c>redis:6379,password=...,abortConnect=false</c>.
    /// </summary>
    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>
    /// Prefix applied to every key this application writes, so a shared Redis instance cannot mix
    /// two environments.
    /// </summary>
    public string InstanceName { get; set; } = "whyland:";

    /// <summary>
    /// Default entry lifetime in minutes when a caller does not pass one: 24 hours (1440), the ceiling
    /// for a cache entry that may only disappear because it expired.
    /// </summary>
    /// <remarks>
    /// A long lifetime is deliberate. Correctness comes from invalidating the entry when the data it was
    /// built from changes, so a deployment can keep serving an unchanged page from Redis all day instead
    /// of re-querying it every few minutes. Lower this only to bound memory, never to hide stale data.
    /// </remarks>
    public int DefaultExpirationMinutes { get; set; } = 24 * 60;
}

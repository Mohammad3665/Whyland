namespace Whyland.Infrastructure.Redis;

/// <summary>Connection settings for the Redis instance behind carts and caching.</summary>
public sealed class RedisOptions
{
    /// <summary>Name of the configuration section these options bind to.</summary>
    public const string SectionName = "Redis";

    /// <summary>StackExchange.Redis connection string, e.g. <c>localhost:6379</c> or <c>redis:6379,password=...,abortConnect=false</c>.</summary>
    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>Prefix applied to every key this application writes, so a shared Redis instance cannot mix two environments.</summary>
    public string InstanceName { get; set; } = "whyland:";

    /// <summary>Default entry lifetime in minutes when a caller does not pass one: 24 hours (1440), the ceiling for a cache entry that may only disappear because it expired.</summary>
    public int DefaultExpirationMinutes { get; set; } = 24 * 60;
}

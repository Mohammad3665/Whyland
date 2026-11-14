using System.Text.Json;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Whyland.Application.Common.Abstractions.Caching;

namespace Whyland.Infrastructure.Redis;

/// <summary>
/// Redis implementation of <see cref="ICacheService"/> (s2.2.4, s3.7).
/// </summary>
/// <remarks>
/// Values are stored as JSON so the cache survives a deployment as long as the shape of the type
/// does; a value that no longer deserializes is treated as a miss and evicted. Redis itself stays
/// optional infrastructure: a failed round trip surfaces as a miss rather than as a request error,
/// because losing the cache must not take the page down with it.
/// </remarks>
/// <param name="connection">The shared multiplexer; one connection serves the whole process.</param>
/// <param name="options">Connection prefix and default lifetime.</param>
public sealed class RedisCacheService(IConnectionMultiplexer connection, IOptions<RedisOptions> options)
    : ICacheService
{
    /// <summary>Web defaults keep the JSON casing identical to what the HTTP endpoints emit.</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IDatabase database = connection.GetDatabase();
    private readonly string prefix = options.Value.InstanceName;
    private readonly TimeSpan defaultExpiration = TimeSpan.FromMinutes(
        Math.Max(1, options.Value.DefaultExpirationMinutes));

    /// <inheritdoc />
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var stored = await database.StringGetAsync(Prefixed(key));

        if (stored.IsNullOrEmpty)
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(stored.ToString(), SerializerOptions);
        }
        catch (JsonException)
        {
            // A value written by an older shape of the type is not worth failing the request for;
            // dropping it makes the next write the only version in the cache.
            await database.KeyDeleteAsync(Prefixed(key));
            return default;
        }
    }

    /// <inheritdoc />
    public Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(value, SerializerOptions);
        return database.StringSetAsync(Prefixed(key), payload, expiration ?? defaultExpiration);
    }

    /// <inheritdoc />
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        database.KeyDeleteAsync(Prefixed(key));

    /// <inheritdoc />
    public async Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        // Read and write are deliberately separate round trips: a producer that takes a long time must
        // not hold a Redis connection, and a failing producer must leave the key untouched.
        var stored = await database.StringGetAsync(Prefixed(key));

        if (!stored.IsNullOrEmpty)
        {
            try
            {
                var cached = JsonSerializer.Deserialize<T>(stored.ToString(), SerializerOptions);

                if (cached is not null)
                    return cached;
            }
            catch (JsonException)
            {
                await database.KeyDeleteAsync(Prefixed(key));
            }
        }

        var produced = await factory(cancellationToken);

        await SetAsync(key, produced, expiration, cancellationToken);

        return produced;
    }

    /// <summary>Applies the configured instance prefix exactly once.</summary>
    /// <param name="key">The logical key supplied by the caller.</param>
    private string Prefixed(string key) => $"{prefix}{key}";
}

using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Whyland.Application.Common.Abstractions.Caching;

namespace Whyland.Infrastructure.Redis;

/// <summary>
/// Redis implementation of <see cref="ICacheService"/> (s2.2.4, s3.7).
/// </summary>
/// <remarks>
/// <para>
/// Values are stored as JSON so the cache survives a deployment as long as the shape of the type
/// does; a value that no longer deserializes is treated as a miss and evicted. Entries live for the
/// configured lifetime (24 hours by default) and are invalidated when the data behind them changes, so
/// the cache does not need a short TTL to stay correct.
/// </para>
/// <para>
/// Redis itself stays optional infrastructure: a failed round trip surfaces as a miss (or a silently
/// skipped write) rather than as a request error, because losing the cache must not take the page down
/// with it.
/// </para>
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
        try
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
        catch (RedisException)
        {
            // The cache is an optimisation: an unreachable Redis means every caller works from the
            // database, which is slower but complete.
            return default;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = JsonSerializer.Serialize(value, SerializerOptions);
            await database.StringSetAsync(Prefixed(key), payload, expiration ?? defaultExpiration);
        }
        catch (RedisException)
        {
            // Nothing to repair: a value that did not reach Redis is simply produced again on the next
            // read instead of being served from a cache that is down.
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await database.KeyDeleteAsync(Prefixed(key));
        }
        catch (RedisException)
        {
            // The entry keeps its 24-hour lifetime and expires on its own.
        }
    }

    /// <inheritdoc />
    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        try
        {
            // SCAN through a server-side cursor instead of KEYS: the instance keeps serving other
            // callers while a large family of keys is walked, and the trip is bounded by page size.
            var pattern = $"{Prefixed(prefix)}*";

            foreach (var endpoint in connection.GetEndPoints())
            {
                var server = connection.GetServer(endpoint);

                // Replicas are read-only and would answer with the primary's keys anyway.
                if (!server.IsConnected || server.IsReplica)
                    continue;

                await foreach (var key in server
                                   .KeysAsync(pattern: pattern, pageSize: 500)
                                   .WithCancellation(cancellationToken))
                {
                    await database.KeyDeleteAsync(key);
                }
            }
        }
        catch (RedisException)
        {
            // As with single-key removal, the entries fall back to their own expiry.
        }
    }

    /// <inheritdoc />
    public async Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        // Read and write are deliberately separate round trips: a producer that takes a long time must
        // not hold a Redis connection, and a failing producer must leave the key untouched.
        var cached = await GetAsync<T>(key, cancellationToken);

        if (cached is not null)
            return cached;

        var produced = await factory(cancellationToken);

        await SetAsync(key, produced, expiration, cancellationToken);

        return produced;
    }

    /// <summary>Applies the configured instance prefix exactly once.</summary>
    /// <param name="key">The logical key supplied by the caller.</param>
    private string Prefixed(string key) => $"{prefix}{key}";
}

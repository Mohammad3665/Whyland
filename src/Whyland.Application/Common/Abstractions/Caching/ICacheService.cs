namespace Whyland.Application.Common.Abstractions.Caching;

/// <summary>
/// Long-lived, process-external key/value storage (s2.2.4, s3.7).
/// </summary>
/// <remarks>
/// <para>
/// Everything stored here must be reproducible from the database: the cache is never the source of
/// truth, so a Redis restart may only cost latency, never data. Callers pass a complete key; the
/// adapter adds its own prefix so several applications can share one Redis instance.
/// </para>
/// <para>
/// Freshness is the writer's job, not the clock's: an entry lives for the configured lifetime (24
/// hours by default) and a mutation invalidates it immediately instead of a caller waiting for a short
/// expiry to paper over a stale value. A slice of data that cannot be invalidated reliably must not be
/// cached at all, and a write must invalidate every key derived from what it changed — usually one
/// <see cref="RemoveAsync"/> for a single record and one <see cref="RemoveByPrefixAsync"/> for the
/// lists built from it.
/// </para>
/// </remarks>
public interface ICacheService
{
    /// <summary>Reads a cached value, or <c>null</c> when the key is absent or holds another type.</summary>
    /// <typeparam name="T">The type the value was stored with.</typeparam>
    /// <param name="key">The logical key, e.g. <c>settings:general</c>.</param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>Stores a value, replacing anything already held under the same key.</summary>
    /// <typeparam name="T">The type of the value; serialized as JSON.</typeparam>
    /// <param name="key">The logical key, e.g. <c>cart:42</c>.</param>
    /// <param name="value">The value to store.</param>
    /// <param name="expiration">
    /// Lifetime of the entry; the configured default (24 hours) when omitted. A shorter lifetime is
    /// the exception — it is not how stale data is supposed to be handled.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default);

    /// <summary>Drops one entry. Removing a missing key is not an error.</summary>
    /// <param name="key">The logical key, e.g. <c>settings:general</c>.</param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Drops every entry whose key starts with <paramref name="prefix"/>, for the invalidation a
    /// single-key removal cannot express (a list, a page range, every variant of one resource).
    /// </summary>
    /// <remarks>
    /// Removal is scoped by the caller-supplied logical prefix, never by the whole instance, and it is
    /// safe to call when nothing matches. Pair it with a stable key shape such as
    /// <c>catalog:categories</c> so one mutation can clear the family of keys it produced.
    /// </remarks>
    /// <param name="prefix">The logical key prefix, e.g. <c>catalog:categories</c>.</param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the cached value, or produces and stores it when the key is missing.
    /// </summary>
    /// <remarks>
    /// The factory result is cached even when it is empty, so a cache miss cannot turn into a stampede
    /// of identical queries. A factory failure is not cached.
    /// </remarks>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">The logical key, e.g. <c>settings:general</c>.</param>
    /// <param name="factory">Produces the value when it is not cached yet.</param>
    /// <param name="expiration">Lifetime of a freshly produced entry; the configured default when omitted.</param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default);
}

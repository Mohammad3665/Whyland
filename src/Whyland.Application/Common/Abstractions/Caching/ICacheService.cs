namespace Whyland.Application.Common.Abstractions.Caching;

/// <summary>Long-lived, process-external key/value storage.</summary>
/// <remarks>The cache is never the source of truth; every entry must be reproducible from the database.</remarks>
public interface ICacheService
{
    /// <summary>Reads a cached value, or <c>null</c> when the key is absent or holds another type.</summary>
    /// <typeparam name="T">The type the value was stored with.</typeparam>
    /// <param name="key">The logical key, e.g. <c>settings:general</c>.</param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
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

    /// <summary>Drops every entry whose key starts with <paramref name="prefix"/>, for the invalidation a single-key removal cannot express (a list, a page range, every variant of one resource).</summary>
    /// <param name="prefix">The logical key prefix, e.g. <c>catalog:categories</c>.</param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default);

    /// <summary>Returns the cached value, or produces and stores it when the key is missing.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="key">The logical key, e.g. <c>settings:general</c>.</param>
    /// <param name="factory">Produces the value when it is not cached yet.</param>
    /// <param name="expiration">Lifetime of a freshly produced entry; the configured default when omitted.</param>
    /// <param name="cancellationToken">A token to cancel the round trip.</param>
    /// <returns>The cached or newly produced value.</returns>
    Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default);
}

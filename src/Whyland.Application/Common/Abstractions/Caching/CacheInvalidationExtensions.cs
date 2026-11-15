namespace Whyland.Application.Common.Abstractions.Caching;

/// <summary>
/// The invalidation side of <see cref="CacheKeys"/>: a handler names the resource, not its keys.
/// </summary>
/// <remarks>
/// Cache entries live for 24 hours and are refreshed by being dropped when the data behind them changes,
/// so every mutating handler ends with one of these calls after the unit of work has committed. Calling
/// them before the commit would let a concurrent read cache the value the transaction has not stored yet.
/// </remarks>
public static class CacheInvalidationExtensions
{
    /// <summary>
    /// Drops the record and every collection of <typeparamref name="T"/> — the invalidation for a
    /// create, delete, reorder or any change a list is derived from.
    /// </summary>
    /// <typeparam name="T">The domain entity that changed.</typeparam>
    /// <param name="cache">The cache to invalidate.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public static Task InvalidateAsync<T>(this ICacheService cache, CancellationToken ct = default) =>
        cache.RemoveByPrefixAsync(CacheKeys.Family<T>(), ct);

    /// <summary>Drops one record, for an update that cannot affect a collection.</summary>
    /// <typeparam name="T">The domain entity that changed.</typeparam>
    /// <param name="cache">The cache to invalidate.</param>
    /// <param name="id">The identifier of the changed record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public static Task InvalidateAsync<T>(this ICacheService cache, object id, CancellationToken ct = default) =>
        cache.RemoveAsync(CacheKeys.For<T>(id), ct);

    /// <summary>Drops one collection variant, when the other variants are still valid.</summary>
    /// <typeparam name="T">The domain entity the list is built from.</typeparam>
    /// <param name="cache">The cache to invalidate.</param>
    /// <param name="scope">The same scope string the reader used.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public static Task InvalidateListAsync<T>(
        this ICacheService cache,
        string scope = "all",
        CancellationToken ct = default) =>
        cache.RemoveAsync(CacheKeys.List<T>(scope), ct);
}

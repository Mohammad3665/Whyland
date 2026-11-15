using System.Globalization;
using Whyland.Domain.Abstractions;

namespace Whyland.Application.Common.Abstractions.Caching;

/// <summary>
/// Builds every cache key from a domain type and an identifier, so no handler has to spell a key.
/// </summary>
/// <remarks>
/// <para>
/// A key is <c>entity:{name}:{version}:{id}</c> for one record and <c>entity:{name}:{version}:list:{scope}</c>
/// for a collection, where <c>{name}</c> comes from the type argument and <c>{version}</c> is bumped once
/// here when the shape of the stored value changes. Because every key of one resource shares the
/// <see cref="Family{T}"/> prefix, one call clears the record together with every list built from it.
/// </para>
/// <para>
/// The type argument always names the domain entity (for example <c>Category</c>), never the DTO that
/// happens to be stored, because the write side has only the entity to hand. A reader caching
/// <c>CategoryListItemDto</c> therefore calls <c>CacheKeys.List&lt;Category&gt;()</c>, and the handler that
/// inserts a category calls <c>cache.InvalidateAsync&lt;Category&gt;()</c>; both meet on the same prefix.
/// </para>
/// </remarks>
public static class CacheKeys
{
    /// <summary>
    /// Version of the stored value shape. Raise it when a cached DTO changes incompatibly: old entries
    /// become unreachable (and expire on their own) instead of being deserialized into the new type.
    /// </summary>
    private const string Version = "v1";

    /// <summary>The key of one record, e.g. <c>entity:category:v1:42</c>.</summary>
    /// <typeparam name="T">The domain entity the record belongs to.</typeparam>
    /// <param name="id">A primitive id or a strongly-typed id; both produce the same key.</param>
    /// <returns>The complete logical key, without the instance prefix.</returns>
    public static string For<T>(object id) => $"{Family<T>()}{Normalize(id)}";

    /// <summary>
    /// The key of a collection of <typeparamref name="T"/>.
    /// </summary>
    /// <remarks>
    /// <paramref name="scope"/> separates genuinely different result sets (a paged listing, a filtered
    /// picker) and defaults to <c>all</c> for the single shared list. Each scope is a separate entry
    /// with its own 24-hour lifetime, so a scope must be built from a small, stable set of values — not
    /// from arbitrary client input — or the cache fills with one-off keys nothing ever reads again.
    /// </remarks>
    /// <typeparam name="T">The domain entity the list is built from.</typeparam>
    /// <param name="scope">A stable name for the variant, e.g. <c>tree</c> or <c>picker:active</c>.</param>
    /// <returns>The complete logical key, without the instance prefix.</returns>
    public static string List<T>(string scope = "all")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);

        return $"{Family<T>()}list:{scope}";
    }

    /// <summary>
    /// The prefix shared by every key of <typeparamref name="T"/>, for prefix invalidation.
    /// </summary>
    /// <typeparam name="T">The domain entity.</typeparam>
    /// <returns>The family prefix, e.g. <c>entity:category:v1:</c>.</returns>
    public static string Family<T>() => $"entity:{typeof(T).Name.ToLowerInvariant()}:{Version}:";

    /// <summary>Reduces a primitive or strongly-typed id to the bare value Redis sees.</summary>
    /// <param name="id">The identifier to render.</param>
    private static string Normalize(object id) => id switch
    {
        // A strongly-typed id must never be formatted through ToString(): a record struct renders as
        // "CategoryId { Value = 42 }", which would key every write differently from every read.
        IStronglyTypedId<long> strong => strong.Value.ToString(CultureInfo.InvariantCulture),
        IStronglyTypedId<Guid> strong => strong.Value.ToString("N", CultureInfo.InvariantCulture),
        IStronglyTypedId<string> strong => strong.Value,
        long value => value.ToString(CultureInfo.InvariantCulture),
        Guid value => value.ToString("N", CultureInfo.InvariantCulture),
        _ => id.ToString() ?? throw new ArgumentException("The identifier cannot be rendered as a cache key.", nameof(id)),
    };
}

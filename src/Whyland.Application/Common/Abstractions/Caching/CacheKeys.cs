using System.Globalization;
using Whyland.Domain.Abstractions;

namespace Whyland.Application.Common.Abstractions.Caching;

/// <summary>Builds every cache key from a domain type and an identifier, so no handler has to spell a key.</summary>
public static class CacheKeys
{
    /// <summary>Version of the stored value shape. Raise it when a cached DTO changes incompatibly: old entries become unreachable (and expire on their own) instead of being deserialized into the new type.</summary>
    private const string Version = "v1";

    /// <summary>The key of one record, e.g. <c>entity:category:v1:42</c>.</summary>
    /// <typeparam name="T">The domain entity the record belongs to.</typeparam>
    /// <param name="id">A primitive id or a strongly-typed id; both produce the same key.</param>
    /// <returns>The complete logical key, without the instance prefix.</returns>
    public static string For<T>(object id) => $"{Family<T>()}{Normalize(id)}";

    /// <summary>The key of a collection of <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The domain entity the list is built from.</typeparam>
    /// <param name="scope">A stable name for the variant, e.g. <c>tree</c> or <c>picker:active</c>.</param>
    /// <returns>The complete logical key, without the instance prefix.</returns>
    public static string List<T>(string scope = "all")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);

        return $"{Family<T>()}list:{scope}";
    }

    /// <summary>The prefix shared by every key of <typeparamref name="T"/>, for prefix invalidation.</summary>
    /// <typeparam name="T">The domain entity.</typeparam>
    /// <returns>The family prefix, e.g. <c>entity:category:v1:</c>.</returns>
    public static string Family<T>() => $"entity:{typeof(T).Name.ToLowerInvariant()}:{Version}:";

    /// <summary>Reduces a primitive or strongly-typed id to the bare value Redis sees.</summary>
    /// <param name="id">The identifier to render.</param>
    /// <exception cref="ArgumentException">Thrown when an argument is invalid.</exception>
    /// <returns>The bare key value Redis stores.</returns>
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

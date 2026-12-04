namespace Whyland.Domain.Model.Blog.BlogCategory.Identifiers;

/// <summary>Key of a blog category row. Wrapping the column type in its own type keeps an id of one aggregate from being handed to another, and it is the only place that knows how this key is generated.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct BlogCategoryId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static BlogCategoryId From(long value) => new(value);
}

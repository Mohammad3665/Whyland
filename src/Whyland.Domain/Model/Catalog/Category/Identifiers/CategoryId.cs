namespace Whyland.Domain.Model.Catalog.Category.Identifiers;

/// <summary>Key of a course category row of the catalogue tree.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct CategoryId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static CategoryId From(long value) => new(value);
}

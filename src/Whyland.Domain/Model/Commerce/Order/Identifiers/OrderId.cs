namespace Whyland.Domain.Model.Commerce.Order.Identifiers;

/// <summary>Key of an order row: the basket a user submitted.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct OrderId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static OrderId From(Guid value) => new(value);
}

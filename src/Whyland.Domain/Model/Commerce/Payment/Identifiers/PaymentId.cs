namespace Whyland.Domain.Model.Commerce.Payment.Identifiers;

/// <summary>Key of a payment record of an order at the gateway.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct PaymentId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The resulting value.</returns>
    public static PaymentId From(Guid value) => new(value);
}

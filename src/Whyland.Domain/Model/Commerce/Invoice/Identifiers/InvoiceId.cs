namespace Whyland.Domain.Model.Commerce.Invoice.Identifiers;

/// <summary>Key of an invoice row issued for a settled order.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct InvoiceId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static InvoiceId From(Guid value) => new(value);
}

namespace Whyland.Domain.Model.Identity.OtpRequest.Identifiers;

/// <summary>Key of one issued one-time code and its delivery outcome.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct OtpRequestId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static OtpRequestId From(Guid value) => new(value);
}

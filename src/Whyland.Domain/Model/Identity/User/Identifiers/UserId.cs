namespace Whyland.Domain.Model.Identity.User.Identifiers;

/// <summary>Key of an account, reached by its phone number.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct UserId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static UserId From(Guid value) => new(value);
}

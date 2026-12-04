namespace Whyland.Domain.Model.Identity.UserProfile.Identifiers;

/// <summary>Key of the optional personal details of an account.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct UserProfileId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static UserProfileId From(Guid value) => new(value);
}

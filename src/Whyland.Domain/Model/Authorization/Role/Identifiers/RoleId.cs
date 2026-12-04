namespace Whyland.Domain.Model.Authorization.Role.Identifiers;

/// <summary>Key of a role row: a named bundle of permissions.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct RoleId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static RoleId From(long value) => new(value);
}

namespace Whyland.Domain.Model.Authorization.Permission.Identifiers;

/// <summary>Key of a permission row: one named capability the panel grants.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct PermissionId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static PermissionId From(long value) => new(value);
}

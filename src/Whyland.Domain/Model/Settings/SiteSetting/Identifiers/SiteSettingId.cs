namespace Whyland.Domain.Model.Settings.SiteSetting.Identifiers;

/// <summary>Key of a site setting row edited from the admin panel.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct SiteSettingId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static SiteSettingId From(long value) => new(value);
}

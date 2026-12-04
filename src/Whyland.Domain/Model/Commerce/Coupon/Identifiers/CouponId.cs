namespace Whyland.Domain.Model.Commerce.Coupon.Identifiers;

/// <summary>Key of a coupon row: a discount code accepted at checkout.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct CouponId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static CouponId From(Guid value) => new(value);
}

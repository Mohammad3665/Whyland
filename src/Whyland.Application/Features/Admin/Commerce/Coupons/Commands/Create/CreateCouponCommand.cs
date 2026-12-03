namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Create;

/// <summary>
/// Command that creates a discount coupon from the admin create modal (s9.4.14).
/// </summary>
/// <param name="Code">The code the customer will type; trimmed and upper-cased by the aggregate.</param>
/// <param name="Type">Percentage or fixed amount.</param>
/// <param name="Value">Percentage (> 0 and < 100) or fixed money amount.</param>
/// <param name="MinOrderAmount">Minimum cart total, or null for none.</param>
/// <param name="UsageLimit">Maximum uses, or null for unlimited.</param>
/// <param name="StartDate">First day of the validity window; the handler turns it into a UTC instant.</param>
/// <param name="EndDate">Last day of the validity window; the handler turns it into a UTC instant.</param>
/// <param name="IsActive">Whether the coupon is enabled on creation.</param>
public sealed record CreateCouponCommand(
    string Code,
    CouponType Type,
    decimal Value,
    decimal? MinOrderAmount,
    int? UsageLimit,
    DateTime StartDate,
    DateTime EndDate,
    bool IsActive) : ICommand<CouponId>;

namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Update;

/// <summary>
/// Command that replaces a coupon definition from the admin edit modal (s9.4.14).
/// </summary>
/// <param name="Id">The coupon to update.</param>
/// <param name="Code">The new code; trimmed and upper-cased by the aggregate.</param>
/// <param name="Type">Percentage or fixed amount.</param>
/// <param name="Value">Percentage (> 0 and < 100) or fixed money amount.</param>
/// <param name="MinOrderAmount">Minimum cart total, or null for none.</param>
/// <param name="UsageLimit">Maximum uses, or null for unlimited.</param>
/// <param name="StartDate">First day of the validity window.</param>
/// <param name="EndDate">Last day of the validity window.</param>
/// <param name="IsActive">Whether the coupon is enabled.</param>
public sealed record UpdateCouponCommand(
    CouponId Id,
    string Code,
    CouponType Type,
    decimal Value,
    decimal? MinOrderAmount,
    int? UsageLimit,
    DateTime StartDate,
    DateTime EndDate,
    bool IsActive) : ICommand;

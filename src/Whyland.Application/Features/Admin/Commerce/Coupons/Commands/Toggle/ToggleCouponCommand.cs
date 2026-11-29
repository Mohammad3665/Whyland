namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Toggle;

/// <summary>
/// Command behind the enable/disable button of the coupon list (s9.4.14). Disabling keeps the row and
/// its history; it only stops the coupon being applicable.
/// </summary>
/// <param name="Id">The coupon to enable or disable.</param>
/// <param name="IsActive">The state the operator asked for.</param>
public sealed record ToggleCouponCommand(CouponId Id, bool IsActive) : ICommand;

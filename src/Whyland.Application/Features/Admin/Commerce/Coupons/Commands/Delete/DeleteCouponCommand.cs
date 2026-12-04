namespace Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Delete;

/// <summary>Command that soft-deletes a coupon from the admin delete confirmation.</summary>
/// <param name="Id">The coupon to remove from the panel.</param>
public sealed record DeleteCouponCommand(CouponId Id) : ICommand;

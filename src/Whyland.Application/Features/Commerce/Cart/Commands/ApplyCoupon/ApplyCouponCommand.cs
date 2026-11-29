using Whyland.Application.Common.Abstractions.Caching;
using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;

namespace Whyland.Application.Features.Commerce.Cart.Commands.ApplyCoupon;

/// <summary>
/// Command that applies one discount code to the signed-in account's cart (s9.3.3, s13.3).
/// </summary>
/// <param name="UserId">The account that owns the cart; taken from the cookie, never from the form.</param>
/// <param name="Code">The code the customer typed; trimmed and matched ignoring case.</param>
public sealed record ApplyCouponCommand(UserId UserId, string Code) : ICommand;

/// <summary>
/// Handles <see cref="ApplyCouponCommand"/> by validating the code against the live cart and storing it.
/// </summary>
/// <remarks>
/// Only the code is stored: the discount is recomputed on every read, so it can never be stale and can
/// never arrive from the browser (s9.3.3). The refusal is split so that a minimum-amount problem is
/// actionable while every other reason reads the same and does not disclose which codes exist (s13.3).
/// </remarks>
/// <param name="pricing">Prices the cart so the minimum and the discount are measured on real totals.</param>
/// <param name="couponRepository">Reads the coupon behind the code.</param>
/// <param name="cartStore">Holds the account's cart.</param>
/// <param name="timeProvider">The clock the coupon window is measured against.</param>
public sealed class ApplyCouponCommandHandler(
    CartPricing pricing,
    IUnitOfWork unitOfWork,
    ICartStore cartStore,
    TimeProvider timeProvider)
    : ICommandHandler<ApplyCouponCommand>
{
    /// <summary>Stores the code, or returns the reason it cannot be applied.</summary>
    /// <param name="command">The account and the code.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<Result> Handle(ApplyCouponCommand command, CancellationToken ct)
    {
        var normalized = CouponEntity.NormalizeCode(command.Code);

        if (normalized.Length == 0)
            return CouponErrors.NotApplicable();

        var priced = await pricing.PriceAsync(command.UserId, ct);

        if (priced.IsFailure)
            return priced.Error;

        var cart = priced.Data!;

        if (cart.Items.Count == 0)
            return CartErrors.Empty();

        var coupon = await unitOfWork.CouponCommandRepository.GetByCodeAsync(normalized, ct);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        if (coupon is null)
            return CouponErrors.NotApplicable();

        // Everything that makes a code unusable in the same way is answered with one message, so the
        // catalog cannot be probed by trying codes (s13.3).
        if (!coupon.IsActive
            || coupon.IsDeleted
            || utcNow < coupon.StartDate
            || utcNow > coupon.EndDate
            || !coupon.HasUsageLeft)
        {
            return CouponErrors.NotApplicable();
        }

        if (coupon.MinOrderAmount is { } minimum && cart.Subtotal < minimum)
            return CouponErrors.MinimumNotReached(minimum);

        // A coupon may never bring the payable amount to zero (s9.4.10).
        if (coupon.CalculateDiscount(cart.Subtotal) >= cart.Subtotal)
            return CouponErrors.DiscountTooLarge();

        var updated = await cartStore.UpdateAsync(
            command.UserId,
            current => current.WithCoupon(normalized),
            ct);

        return updated.IsFailure ? updated.Error : Result.Success();
    }
}

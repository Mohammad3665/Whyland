using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Domain.Model.Commerce.Cart.Errors;
using Whyland.Shared.Dtos.Commerce.Cart;
using CartEntity = Whyland.Domain.Model.Commerce.Cart.Cart;
using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;

namespace Whyland.Application.Features.Commerce.Cart;

/// <summary>
/// Prices a stored cart the one way the whole application does: resolve the catalog rows, drop the
/// lines that can no longer be bought, recompute every total and re-evaluate the applied coupon
/// (s9.3.3, s9.4).
/// </summary>
/// <remarks>
/// Both the cart page and the checkout summary read through this type, so they can never disagree about
/// what the customer is going to pay. Nothing is taken from the browser: the cart contributes course ids
/// and a coupon code, and every amount is recomputed here.
/// </remarks>
/// <param name="unitOfWork">Resolves the catalog rows and the coupon behind the stored values.</param>
/// <param name="cartStore">Holds the account's cart and is pruned when a line or coupon became invalid.</param>
/// <param name="timeProvider">The clock the coupon window and usage rules are measured against.</param>
public sealed class CartPricing(
    IUnitOfWork unitOfWork,
    ICartStore cartStore,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Returns the priced cart, an empty result when nothing is stored, or the failure the store or the
    /// catalog reported.
    /// </summary>
    /// <param name="userId">The account whose cart is priced.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<Result<PricedCart>> PriceAsync(UserId userId, CancellationToken ct)
    {
        var stored = await cartStore.GetAsync(userId, ct);
        if (stored.IsFailure)
            return stored.Error;

        var cart = stored.Data!;

        // Nothing to price: clear a coupon that outlived its lines so it is not applied to a later basket.
        if (cart.IsEmpty)
        {
            if (cart.CouponCode is not null)
                _ = await cartStore.UpdateAsync(userId, current => current.WithoutCoupon(), ct);

            return PricedCart.Empty;
        }

        var courses = await unitOfWork.CartQueryRepository.GetCoursesAsync(
            userId,
            cart.Items.Select(x => x.CourseId).ToList(),
            ct);

        var byId = courses.ToDictionary(x => x.CourseId);
        var lines = new List<CartItemDto>(cart.Items.Count);
        var dropped = new List<CourseId>();

        foreach (var item in cart.Items)
        {
            if (!byId.TryGetValue(item.CourseId.Value, out var course) || !course.IsPurchasable || course.IsOwned)
            {
                dropped.Add(item.CourseId);
                continue;
            }

            lines.Add(new CartItemDto(
                course.CourseId,
                course.Name,
                course.Slug,
                course.ImageUrl,
                course.InstructorName,
                item.Quantity,
                course.Price,
                course.FinalPrice));
        }

        var pruned = cart;

        if (dropped.Count > 0)
        {
            // A line that cannot be bought is dropped from the stored cart too, so the user is never
            // offered a checkout that would fail (s9.3.3).
            var updated = await cartStore.UpdateAsync(
                userId,
                current => dropped.Aggregate(current, (running, id) => running.Remove(id)),
                ct);

            if (updated.IsFailure)
                return CartErrors.StorageFailed();

            pruned = updated.Data!;
        }

        if (lines.Count == 0)
            return PricedCart.WithRemovedCouponIfNeeded(pruned);

        var subtotal = lines.Sum(x => x.FinalPrice ?? 0m);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        CouponEntity? coupon = null;
        var couponRemoved = false;

        if (pruned.CouponCode is { } code)
        {
            var storedCoupon = await unitOfWork.CouponCommandRepository.GetByCodeAsync(
                CouponEntity.NormalizeCode(code),
                ct);

            // A coupon that lost its eligibility — expired, used up, or now below its minimum — is
            // dropped and reported, so the page never shows a discount that would not be granted
            // (s9.3.3, s9.4.8).
            if (storedCoupon is not null
                && storedCoupon.IsApplicableAt(utcNow, subtotal)
                && storedCoupon.CalculateDiscount(subtotal) < subtotal)
            {
                coupon = storedCoupon;
            }
            else
            {
                couponRemoved = true;

                var updated = await cartStore.UpdateAsync(userId, current => current.WithoutCoupon(), ct);

                if (updated.IsFailure)
                    return CartErrors.StorageFailed();

                pruned = updated.Data!;
            }
        }

        var discount = coupon?.CalculateDiscount(subtotal) ?? 0m;

        return new PricedCart(
            pruned,
            lines,
            subtotal,
            coupon,
            coupon?.Code,
            discount,
            subtotal - discount,
            couponRemoved);
    }
}

/// <summary>
/// The result of pricing a cart: its lines, the coupon that survived evaluation and the amounts the
/// pages render (s13.3).
/// </summary>
/// <param name="Cart">The cart after pruning.</param>
/// <param name="Items">The purchasable lines with their effective prices.</param>
/// <param name="Subtotal">Sum of the line totals after the course-level discounts.</param>
/// <param name="Coupon">The coupon that is applicable now, or null when none is.</param>
/// <param name="CouponCode">The applied coupon code, or null.</param>
/// <param name="CouponDiscount">The discount the coupon grants now; 0 when none applies.</param>
/// <param name="TotalAmount">The payable amount after the coupon discount.</param>
/// <param name="CouponRemoved">True when a stored coupon was no longer valid and was dropped.</param>
public sealed record PricedCart(
    CartEntity Cart,
    IReadOnlyList<CartItemDto> Items,
    decimal Subtotal,
    CouponEntity? Coupon,
    string? CouponCode,
    decimal CouponDiscount,
    decimal TotalAmount,
    bool CouponRemoved)
{
    /// <summary>An empty, fully priced cart.</summary>
    public static PricedCart Empty => new(CartEntity.Empty, [], 0m, null, null, 0m, 0m, false);

    /// <summary>A cart whose lines are all gone, with the coupon state the caller can render.</summary>
    /// <param name="cart">The pruned cart.</param>
    public static PricedCart WithRemovedCouponIfNeeded(CartEntity cart) =>
        new(cart, [], 0m, null, null, 0m, 0m, cart.CouponCode is not null);

    /// <summary>The cart as the cart page and the checkout summary render it.</summary>
    public CartDto ToCartDto() => new(Items, Subtotal, Items.Count, CouponCode, CouponDiscount, TotalAmount);
}

using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Application.Features.Commerce.Cart.Queries.GetCart;

/// <summary>
/// Handles <see cref="GetCartQuery"/> by pricing the stored cart with the rule the checkout uses.
/// </summary>
/// <remarks>
/// The cart is the only source of the ids and the coupon code, never of the money: every price, the
/// coupon discount and the payable total are recomputed here (s9.3.3). A line that can no longer be
/// bought and a coupon that is no longer valid are dropped from the stored cart as well.
/// </remarks>
/// <param name="pricing">The shared cart pricing rule.</param>
public sealed class GetCartQueryHandler(CartPricing pricing)
    : IQueryHandler<GetCartQuery, CartDto>
{
    /// <summary>
    /// Returns the purchasable lines and the totals, an empty cart when nothing is stored, or an error
    /// when the store or the catalog cannot be read.
    /// </summary>
    /// <param name="query">The account whose cart is read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<Result<CartDto>> Handle(GetCartQuery query, CancellationToken ct)
    {
        var priced = await pricing.PriceAsync(query.UserId, ct);

        return priced.IsFailure ? priced.Error : priced.Data!.ToCartDto();
    }
}

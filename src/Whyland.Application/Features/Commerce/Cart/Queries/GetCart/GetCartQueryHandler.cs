using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Application.Features.Commerce.Cart.Queries.GetCart;

/// <summary>Handles <see cref="GetCartQuery"/> by pricing the stored cart with the rule the checkout uses.</summary>
/// <param name="pricing">The shared cart pricing rule.</param>
public sealed class GetCartQueryHandler(CartPricing pricing)
    : IQueryHandler<GetCartQuery, CartDto>
{
    /// <summary>Returns the purchasable lines and the totals, an empty cart when nothing is stored, or an error when the store or the catalog cannot be read.</summary>
    /// <param name="query">The account whose cart is read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the cart, or the reason the operation failed.</returns>
    public async Task<Result<CartDto>> Handle(GetCartQuery query, CancellationToken ct)
    {
        var priced = await pricing.PriceAsync(query.UserId, ct);

        return priced.IsFailure ? priced.Error : priced.Data!.ToCartDto();
    }
}

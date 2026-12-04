using Whyland.Application.Features.Commerce.Cart;
using Whyland.Shared.Dtos.Commerce.Checkout;

namespace Whyland.Application.Features.Commerce.Checkout.Queries.GetCheckoutSummary;

/// <summary>Handles <see cref="GetCheckoutSummaryQuery"/> by pricing the cart and reading the customer fields.</summary>
/// <param name="pricing">The shared cart pricing rule.</param>
/// <param name="unitOfWork">Reads the customer fields.</param>
public sealed class GetCheckoutSummaryQueryHandler(CartPricing pricing, IUnitOfWork unitOfWork)
    : IQueryHandler<GetCheckoutSummaryQuery, CheckoutSummaryDto>
{
    /// <summary>Returns the priced cart with the customer it will be stamped with.</summary>
    /// <param name="query">The account checking out.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the checkout summary, or the reason the operation failed.</returns>
    public async Task<Result<CheckoutSummaryDto>> Handle(
        GetCheckoutSummaryQuery query,
        CancellationToken ct)
    {
        var priced = await pricing.PriceAsync(query.UserId, ct);

        if (priced.IsFailure)
            return priced.Error;

        var customer = await unitOfWork.CheckoutQueryRepository.GetCustomerFieldsAsync(query.UserId, ct);

        if (customer is null)
            return CheckoutErrors.AccountNotFound();

        var cart = priced.Data!;

        return new CheckoutSummaryDto(
            cart.Items,
            cart.Subtotal,
            cart.CouponCode,
            cart.CouponDiscount,
            cart.TotalAmount,
            customer.FirstName,
            customer.LastName,
            customer.PhoneNumber,
            customer.Email,
            cart.CouponRemoved);
    }
}

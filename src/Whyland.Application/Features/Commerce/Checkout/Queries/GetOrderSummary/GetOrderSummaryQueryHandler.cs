using Whyland.Shared.Dtos.Commerce.Checkout;

namespace Whyland.Application.Features.Commerce.Checkout.Queries.GetOrderSummary;

/// <summary>Handles <see cref="GetOrderSummaryQuery"/> by reading the order through the checkout read side.</summary>
/// <param name="unitOfWork">Provides the checkout read repository.</param>
public sealed class GetOrderSummaryQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetOrderSummaryQuery, OrderSummaryDto>
{
    /// <summary>Returns the order summary, or a not-found failure.</summary>
    /// <param name="query">The account and the order.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the order summary, or the reason the operation failed.</returns>
    public async Task<Result<OrderSummaryDto>> Handle(GetOrderSummaryQuery query, CancellationToken ct)
    {
        var order = await unitOfWork.CheckoutQueryRepository.GetOrderSummaryAsync(
            query.UserId,
            query.OrderId,
            ct);

        if (order is null)
            return OrderErrors.NotFound(query.OrderId);

        return order;
    }
}

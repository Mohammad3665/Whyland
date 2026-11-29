using Whyland.Shared.Dtos.Commerce.Checkout;

namespace Whyland.Application.Features.Commerce.Checkout.Queries.GetOrderSummary;

/// <summary>
/// Query behind step three of the checkout: one order of the account, with its lines and the invoice it
/// produced (s13.4.3).
/// </summary>
/// <param name="UserId">The account that owns the order; taken from the cookie.</param>
/// <param name="OrderId">The order the result page is showing.</param>
public sealed record GetOrderSummaryQuery(UserId UserId, OrderId OrderId)
    : IQuery<OrderSummaryDto>;

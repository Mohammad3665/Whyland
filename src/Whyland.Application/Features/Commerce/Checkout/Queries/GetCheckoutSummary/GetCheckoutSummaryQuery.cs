using Whyland.Shared.Dtos.Commerce.Checkout;

namespace Whyland.Application.Features.Commerce.Checkout.Queries.GetCheckoutSummary;

/// <summary>
/// Query behind step one of the checkout: what the customer is about to pay, and who is buying (s13.4.1).
/// </summary>
/// <param name="UserId">The account checking out; taken from the cookie.</param>
public sealed record GetCheckoutSummaryQuery(UserId UserId) : IQuery<CheckoutSummaryDto>;

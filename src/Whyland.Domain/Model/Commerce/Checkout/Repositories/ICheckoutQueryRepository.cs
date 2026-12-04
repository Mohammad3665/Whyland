using Whyland.Shared.Dtos.Commerce.Checkout;

namespace Whyland.Domain.Model.Commerce.Checkout.Repositories;

/// <summary>Read side of the checkout pages: the customer snapshot an order is stamped with and the order summary the payment result page renders.</summary>
/// <remarks>Every read is scoped by the account id, so one customer's order is never shown to another.</remarks>
public interface ICheckoutQueryRepository
{
    /// <summary>Returns the name, phone and e-mail the order and its invoice are stamped with, or null when the account no longer exists.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CheckoutCustomerDto?> GetCustomerAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns the same customer with the name split into its parts, for the read-only fields of the checkout page; null when the account no longer exists.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CheckoutCustomerFieldsDto?> GetCustomerFieldsAsync(
        UserId userId,
        CancellationToken ct = default);

    /// <summary>Returns one order of the account with its lines, its payment state and the invoice it produced, or null when it does not exist or belongs to someone else.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="orderId">The order to read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<OrderSummaryDto?> GetOrderSummaryAsync(
        UserId userId,
        OrderId orderId,
        CancellationToken ct = default);
}

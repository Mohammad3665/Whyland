using Whyland.Domain.Common.Errors;

namespace Whyland.Application.Features.Commerce.Checkout;

/// <summary>The failures the checkout flow itself reports — the ones that belong to no single aggregate .</summary>
public static class CheckoutErrors
{
    /// <summary>A payable order needs a phone number on the account.</summary>
    /// <returns>The error for a missing phone number.</returns>
    public static DomainError PhoneRequired() =>
        DomainError.For("Checkout", nameof(PhoneRequired), ErrorType.Validation, field: "PhoneNumber");

    /// <summary>The cart has nothing chargeable: it is empty, or every line is free, and zero-amount orders are not supported in this version.</summary>
    /// <returns>The error for an order with nothing to charge.</returns>
    public static DomainError NothingToCharge() =>
        DomainError.For("Checkout", nameof(NothingToCharge), ErrorType.Validation);

    /// <summary>The gateway could not open a payment attempt, so no payment URL exists.</summary>
    /// <returns>The error saying the payment request failed.</returns>
    public static DomainError PaymentRequestFailed() =>
        DomainError.For("Checkout", nameof(PaymentRequestFailed), ErrorType.Unexpected);

    /// <summary>The gateway refused or could not confirm the payment.</summary>
    /// <returns>The error saying the payment failed.</returns>
    public static DomainError PaymentFailed() =>
        DomainError.For("Checkout", nameof(PaymentFailed), ErrorType.Validation);

    /// <summary>The money was taken for an order whose pending window had already closed: the payment is recorded but no access is granted and no invoice is issued, so the case has to be reviewed.</summary>
    /// <returns>The error for an order whose payment window has closed.</returns>
    public static DomainError OrderExpired() =>
        DomainError.For("Checkout", nameof(OrderExpired), ErrorType.Conflict);

    /// <summary>The callback arrived for an attempt that is no longer awaiting a result.</summary>
    /// <returns>The error for a payment that is no longer pending.</returns>
    public static DomainError PaymentNotPending() =>
        DomainError.For("Checkout", nameof(PaymentNotPending), ErrorType.Conflict);

    /// <summary>The order state the flow needs is not the state it found.</summary>
    /// <returns>The error for an order that is no longer pending.</returns>
    public static DomainError OrderNotPending() =>
        DomainError.For("Checkout", nameof(OrderNotPending), ErrorType.Conflict);

    /// <summary>The checkout could not be written; nothing was charged and nothing was granted.</summary>
    /// <returns>The error saying the change could not be stored.</returns>
    public static DomainError PersistenceFailed() =>
        DomainError.For("Checkout", nameof(PersistenceFailed), ErrorType.Unexpected);

    /// <summary>The signed-in account no longer exists, so there is nobody to sell to.</summary>
    /// <returns>The error for an account that does not exist.</returns>
    public static DomainError AccountNotFound() =>
        DomainError.For("Checkout", nameof(AccountNotFound), ErrorType.NotFound);

    /// <summary>The chosen payment method is not one this deployment offers.</summary>
    /// <returns>The error for a payment method the shop does not offer.</returns>
    public static DomainError PaymentMethodUnavailable() =>
        DomainError.For("Checkout", nameof(PaymentMethodUnavailable), ErrorType.Validation);
}

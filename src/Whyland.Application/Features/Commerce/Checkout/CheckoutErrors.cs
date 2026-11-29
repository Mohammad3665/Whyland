using Whyland.Domain.Common.Errors;

namespace Whyland.Application.Features.Commerce.Checkout;

/// <summary>
/// The failures the checkout flow itself reports — the ones that belong to no single aggregate
/// (s9.6.1, s13.4).
/// </summary>
/// <remarks>
/// Codes are namespaced under <c>Checkout</c>; the wording lives in the localization catalog, like
/// every other error the application returns.
/// </remarks>
public static class CheckoutErrors
{
    /// <summary>A payable order needs a phone number on the account (s5.5, s13.4.1).</summary>
    public static DomainError PhoneRequired() =>
        DomainError.For("Checkout", nameof(PhoneRequired), ErrorType.Validation, field: "PhoneNumber");

    /// <summary>
    /// The cart has nothing chargeable: it is empty, or every line is free, and zero-amount orders are
    /// not supported in this version (s9.4.10).
    /// </summary>
    public static DomainError NothingToCharge() =>
        DomainError.For("Checkout", nameof(NothingToCharge), ErrorType.Validation);

    /// <summary>The gateway could not open a payment attempt, so no payment URL exists.</summary>
    public static DomainError PaymentRequestFailed() =>
        DomainError.For("Checkout", nameof(PaymentRequestFailed), ErrorType.Unexpected);

    /// <summary>The gateway refused or could not confirm the payment (s13.4.3).</summary>
    public static DomainError PaymentFailed() =>
        DomainError.For("Checkout", nameof(PaymentFailed), ErrorType.Validation);

    /// <summary>
    /// The money was taken for an order whose pending window had already closed: the payment is recorded
    /// but no access is granted and no invoice is issued, so the case has to be reviewed (s9.6.1).
    /// </summary>
    public static DomainError OrderExpired() =>
        DomainError.For("Checkout", nameof(OrderExpired), ErrorType.Conflict);

    /// <summary>The callback arrived for an attempt that is no longer awaiting a result.</summary>
    public static DomainError PaymentNotPending() =>
        DomainError.For("Checkout", nameof(PaymentNotPending), ErrorType.Conflict);

    /// <summary>The order state the flow needs is not the state it found.</summary>
    public static DomainError OrderNotPending() =>
        DomainError.For("Checkout", nameof(OrderNotPending), ErrorType.Conflict);

    /// <summary>The checkout could not be written; nothing was charged and nothing was granted.</summary>
    public static DomainError PersistenceFailed() =>
        DomainError.For("Checkout", nameof(PersistenceFailed), ErrorType.Unexpected);

    /// <summary>The signed-in account no longer exists, so there is nobody to sell to.</summary>
    public static DomainError AccountNotFound() =>
        DomainError.For("Checkout", nameof(AccountNotFound), ErrorType.NotFound);

    /// <summary>The chosen payment method is not one this deployment offers (s9.8).</summary>
    public static DomainError PaymentMethodUnavailable() =>
        DomainError.For("Checkout", nameof(PaymentMethodUnavailable), ErrorType.Validation);
}

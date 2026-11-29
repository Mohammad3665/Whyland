using Whyland.Domain.Common.Errors;

using PaymentEntity = Whyland.Domain.Model.Commerce.Payment.Entities.Payment;

namespace Whyland.Domain.Model.Commerce.Payment.Errors;

/// <summary>
/// Every failure the <see cref="PaymentEntity"/> aggregate can report (s9.9, s9.10).
/// </summary>
public static class PaymentErrors
{
    /// <summary>The authorised amount is not a payable money amount.</summary>
    public static DomainError InvalidAmount() =>
        DomainError.For<PaymentEntity>(nameof(InvalidAmount), ErrorType.Validation);

    /// <summary>The gateway answered with an empty authority or reference.</summary>
    /// <param name="field">The value the gateway left empty.</param>
    public static DomainError InvalidGatewayReference(string field) =>
        DomainError.For<PaymentEntity>(nameof(InvalidGatewayReference), ErrorType.Validation, field);

    /// <summary>
    /// The transition is not allowed from the payment's current state: a settled payment is final, so a
    /// replayed gateway answer changes nothing (s9.10).
    /// </summary>
    /// <param name="status">The state the transition was attempted from.</param>
    public static DomainError InvalidTransition(PaymentStatus status) =>
        DomainError.For<PaymentEntity>(
            nameof(InvalidTransition), ErrorType.Conflict, field: null, ("Status", status));

    /// <summary>No payment carries that gateway authority.</summary>
    /// <param name="authority">The gateway handle that was looked up.</param>
    public static DomainError NotFound(string authority) =>
        DomainError.For<PaymentEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Authority", authority));

    /// <summary>The provider could not be reached or refused to open an attempt.</summary>
    public static DomainError RequestFailed() =>
        DomainError.For<PaymentEntity>(nameof(RequestFailed), ErrorType.Unexpected);

    /// <summary>The provider could not be reached or could not confirm the attempt.</summary>
    public static DomainError VerifyFailed() =>
        DomainError.For<PaymentEntity>(nameof(VerifyFailed), ErrorType.Unexpected);

    /// <summary>The payment attempts could not be read (persistence failure); masked behind a generic message.</summary>
    public static DomainError ListFailed() =>
        DomainError.For<PaymentEntity>(nameof(ListFailed), ErrorType.Unexpected);
}

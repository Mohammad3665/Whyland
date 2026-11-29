namespace Whyland.Application.Common.Interfaces.Services;

/// <summary>
/// The payment provider boundary (s9.8): the application starts a payment and verifies its result
/// through this port, so the order and payment rules never depend on a concrete gateway.
/// </summary>
/// <remarks>
/// <para>
/// A request opens an attempt and returns the handle its callback will arrive with, plus the address
/// the browser must be sent to. A verification asks the provider whether the money was actually taken;
/// the application acts on that answer, never on the query string the browser returns (s9.6).
/// </para>
/// <para>
/// Both calls answer with <see cref="Result"/> failures instead of throwing, because an unreachable
/// provider is an expected outcome of a checkout and must end as a failed payment, not a 500.
/// </para>
/// </remarks>
public interface IPaymentGateway
{
    /// <summary>The gateway's display name, recorded in logs and used to label metrics.</summary>
    string Name { get; }

    /// <summary>
    /// Opens a payment attempt for the amount and returns its handle and redirect address.
    /// </summary>
    /// <param name="request">The amount, description, callback address and customer contact.</param>
    /// <param name="ct">A token to cancel the round trip.</param>
    Task<Result<PaymentGatewayRequest>> RequestAsync(
        PaymentGatewayRequestInput request,
        CancellationToken ct = default);

    /// <summary>
    /// Asks the provider whether the attempt was paid. The amount must match the one that was requested.
    /// </summary>
    /// <param name="request">The handle and the amount to verify.</param>
    /// <param name="ct">A token to cancel the round trip.</param>
    Task<Result<PaymentGatewayVerification>> VerifyAsync(
        PaymentGatewayVerificationInput request,
        CancellationToken ct = default);
}

/// <summary>What the application asks the provider to start.</summary>
/// <param name="Amount">Amount to charge, in the currency the provider expects.</param>
/// <param name="Description">Text shown to the payer on the gateway page.</param>
/// <param name="CallbackUrl">Absolute address the provider returns the browser to.</param>
/// <param name="PhoneNumber">Payer's phone, when it is known.</param>
/// <param name="Email">Payer's e-mail, when it is known.</param>
/// <param name="OrderId">The order the attempt belongs to, for the provider's own reporting.</param>
public sealed record PaymentGatewayRequestInput(
    decimal Amount,
    string Description,
    string CallbackUrl,
    string? PhoneNumber,
    string? Email,
    Guid OrderId);

/// <summary>A started attempt: the handle its callback carries and where to send the browser.</summary>
/// <param name="Authority">The provider's handle for this attempt.</param>
/// <param name="RedirectUrl">The address the browser must be sent to.</param>
public sealed record PaymentGatewayRequest(string Authority, string RedirectUrl);

/// <summary>What the application asks the provider to confirm.</summary>
/// <param name="Authority">The provider's handle for the attempt.</param>
/// <param name="Amount">The amount that was requested; a mismatch is refused by the provider.</param>
public sealed record PaymentGatewayVerificationInput(string Authority, decimal Amount);

/// <summary>The provider's answer about one attempt.</summary>
/// <param name="IsSuccessful">Whether the money was taken.</param>
/// <param name="ReferenceNumber">The provider's reference for the settled payment, when it succeeded.</param>
/// <param name="FailureReason">Why it did not succeed, for the log; never shown verbatim to the user.</param>
public sealed record PaymentGatewayVerification(
    bool IsSuccessful,
    string? ReferenceNumber,
    string? FailureReason);

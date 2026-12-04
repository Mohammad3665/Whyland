namespace Whyland.Application.Common.Interfaces.Services;

/// <summary>Abstraction over sending an SMS, so the login flow never depends on a concrete provider.</summary>
public interface ISmsService
{
    /// <summary>Sends a raw message to a phone number and reports the outcome, so callers can react to a failed delivery. Implementations must not log the OTP in production.</summary>
    /// <param name="phoneNumber">The phone number.</param>
    /// <param name="message">The message.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The outcome of the send, with the provider reference when it succeeded.</returns>
    Task<SendSmsResult> SendAsync(string phoneNumber, string message, CancellationToken ct = default);

    /// <summary>Sends a template-based message to a phone number and reports the outcome, so callers can react to a failed delivery.</summary>
    /// <param name="phoneNumber">The phone number.</param>
    /// <param name="templateCode">The template code.</param>
    /// <param name="parameters">The template parameter values.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The outcome of the send, with the provider reference when it succeeded.</returns>
    Task<SendSmsResult> SendTemplateAsync(
        string phoneNumber, string templateCode,
        IReadOnlyDictionary<string, object?> parameters, CancellationToken ct = default);
}

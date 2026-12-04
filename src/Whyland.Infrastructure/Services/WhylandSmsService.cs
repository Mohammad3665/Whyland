using Mapster;
using Whyland.Sms.Provider.Client;

namespace Whyland.Infrastructure.Services;

/// <summary><see cref="ISmsService"/> backed by the standalone Whyland.Sms API.</summary>
/// <param name="client">HTTP client of the SMS service.</param>
/// <param name="logger">Structured logger.</param>
public sealed class WhylandSmsService(
    SmsProviderClient client,
    ILogger<WhylandSmsService> logger
) : ISmsService
{
    /// <summary>Sends through the SMS service and reports the outcome to the caller.</summary>
    /// <param name="phoneNumber">The phone number.</param>
    /// <param name="message">The message.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The outcome of the send, including the provider reference.</returns>
    public async Task<SendSmsResult> SendAsync(string phoneNumber, string message, CancellationToken ct = default)
    {
        var result = await client.SendAsync(phoneNumber, message, ct);

        if (!result.Success)
        {
            logger.LogWarning(
                "SMS delivery for {Phone} failed with {ErrorCode} (delivery unknown: {DeliveryUnknown})",
                phoneNumber,
                result.ErrorCode,
                result.DeliveryUnknown);
        }

        return result.Adapt<SendSmsResult>();
    }

    /// <summary>Sends a template-based SMS and reports the outcome to the caller.</summary>
    /// <param name="phoneNumber">The phone number.</param>
    /// <param name="templateCode">The template code.</param>
    /// <param name="parameters">The template parameter values.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The outcome of the send, including the provider reference.</returns>
    public Task<SendSmsResult> SendTemplateAsync(
        string phoneNumber, string templateCode,
        IReadOnlyDictionary<string, object?> parameters, CancellationToken ct = default)
        => client.SendTemplateAsync(phoneNumber, templateCode, parameters, ct)
            .ContinueWith(t => t.Result.Adapt<SendSmsResult>(), ct);
}

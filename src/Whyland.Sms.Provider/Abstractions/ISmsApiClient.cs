namespace Whyland.Sms.Provider.Abstractions;

/// <summary>Refit definition of the versioned SMS API. Paths carry the version so an incompatible service release cannot be reached silently.</summary>
public interface ISmsApiClient
{
    /// <summary>Posts one send request to <c>/api/v1/sms/send</c>.</summary>
    /// <param name="request">The request.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The provider's answer to the send request.</returns>
    [Post("/api/v1/sms/send")]
    Task<ApiResponse<SmsSendApiResponse>> SendAsync(
        [Body] SmsSendApiRequest request,
        CancellationToken ct);

    /// <summary>Reads one template definition by code.</summary>
    /// <param name="code">The code.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The provider's template definition.</returns>
    [Get("/api/v1/sms/templates/{code}")]
    Task<ApiResponse<SmsTemplateApiResponse>> GetTemplateAsync(
        string code,
        CancellationToken ct);
}

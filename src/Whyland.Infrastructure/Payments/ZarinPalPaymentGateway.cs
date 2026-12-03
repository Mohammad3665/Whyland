using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Whyland.Application.Common.Interfaces.Services;
using Whyland.Domain.Model.Commerce.Payment.Errors;
using Whyland.Infrastructure.Observability;

namespace Whyland.Infrastructure.Payments;

/// <summary>
/// The ZarinPal v4 gateway, adapted from the sandbox integration used before this project (s9.8).
/// </summary>
/// <remarks>
/// <para>
/// Only the two calls the application needs are here — open an attempt and verify it — and every URL and
/// the merchant id come from configuration, so pointing at the sandbox (the default) or at production is
/// a settings change, never a code change.
/// </para>
/// <para>
/// The amounts this application stores are Toman, so the request asks ZarinPal for <c>IRT</c> instead of
/// converting silently; a conversion here would be a second, invisible money rule.
/// </para>
/// </remarks>
/// <param name="configuration">Source of the merchant id and the provider endpoints.</param>
/// <param name="httpClientFactory">Named client factory providing pooled, instrumented connections.</param>
public sealed class ZarinPalPaymentGateway(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory) : IPaymentGateway
{
    /// <summary>Prefix of the reference stored when the provider settles an attempt.</summary>
    private const string PaymentGatewayUrlSuffix = "/pg/StartPay/";

    /// <inheritdoc />
    public string Name => "zarinpal";

    /// <summary>The merchant id configured for this deployment.</summary>
    private string MerchantId =>
        configuration["ZarinPal:MerchantId"] ?? "00000000-0000-0000-0000-000000000000";

    /// <summary>Base address of the provider: the sandbox unless production was configured explicitly.</summary>
    private string BaseUrl
    {
        get
        {
            var configured = configuration["ZarinPal:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(configured))
                return configured.TrimEnd('/');

            var useSandbox = !bool.TryParse(configuration["ZarinPal:UseSandbox"], out var configuredSandbox)
                || configuredSandbox;

            return useSandbox
                ? "https://sandbox.zarinpal.com"
                : "https://payment.zarinpal.com";
        }
    }

    private string RequestUrl => $"{BaseUrl}/pg/v4/payment/request.json";

    private string VerifyUrl => $"{BaseUrl}/pg/v4/payment/verify.json";

    private string StartPayUrl => $"{BaseUrl}{PaymentGatewayUrlSuffix}";

    /// <inheritdoc />
    public async Task<Result<PaymentGatewayRequest>> RequestAsync(
        PaymentGatewayRequestInput request,
        CancellationToken ct = default)
    {
        var payload = new ZarinPalRequestDto
        {
            MerchantId = MerchantId,
            Amount = ToGatewayAmount(request.Amount),
            Currency = "IRT",
            CallbackUrl = request.CallbackUrl,
            Description = request.Description,
            Email = request.Email,
            Mobile = request.PhoneNumber,
        };

        HttpResponseMessage response;
        using var client = httpClientFactory.CreateClient(HttpClientNames.ZarinPal);

        try
        {
            response = await client.PostAsJsonAsync(RequestUrl, payload, ct);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return PaymentErrors.RequestFailed();
        }

        if (!response.IsSuccessStatusCode)
            return PaymentErrors.RequestFailed();

        var result = await response.Content.ReadFromJsonAsync<ZarinPalResponseDto>(ct);

        if (result?.Data?.Authority is not { Length: > 0 } authority)
            return PaymentErrors.RequestFailed();

        return new PaymentGatewayRequest(authority, $"{StartPayUrl}{authority}");
    }

    /// <inheritdoc />
    public async Task<Result<PaymentGatewayVerification>> VerifyAsync(
        PaymentGatewayVerificationInput request,
        CancellationToken ct = default)
    {
        var payload = new ZarinPalVerifyDto
        {
            MerchantId = MerchantId,
            Amount = ToGatewayAmount(request.Amount),
            Authority = request.Authority,
        };

        HttpResponseMessage response;
        using var client = httpClientFactory.CreateClient(HttpClientNames.ZarinPal);

        try
        {
            response = await client.PostAsJsonAsync(VerifyUrl, payload, ct);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return PaymentErrors.VerifyFailed();
        }

        if (!response.IsSuccessStatusCode)
            return PaymentErrors.VerifyFailed();

        var result = await response.Content.ReadFromJsonAsync<ZarinPalVerifyResponseDto>(ct);

        if (result?.Data is null)
            return PaymentErrors.VerifyFailed();

        // 100: settled now. 101: already settled — both mean the money is there and the attempt is paid,
        // which is exactly what makes a replayed callback safe (s9.10).
        if (result.Data.Code is not (100 or 101))
            return new PaymentGatewayVerification(false, null, GetErrorMessage(result.Data.Code));

        return new PaymentGatewayVerification(true, result.Data.RefId.ToString(), null);
    }

    /// <summary>
    /// Rounds the stored Toman amount to the integer the provider accepts.
    /// </summary>
    /// <param name="amount">The amount in Toman.</param>
    private static long ToGatewayAmount(decimal amount) =>
        (long)Math.Round(amount, MidpointRounding.AwayFromZero);

    /// <summary>Turns the provider's numeric error code into a message for the log, never for the user.</summary>
    /// <param name="code">The code ZarinPal answered with.</param>
    private static string GetErrorMessage(int code) => code switch
    {
        -1 => "Invalid parameters",
        -2 => "Invalid merchant id",
        -3 => "Invalid amount",
        -4 => "Invalid callback url",
        -9 => "Validation error",
        -10 => "Invalid merchant or terminal",
        -11 => "Request not found",
        -21 => "Payment not found",
        -22 => "Invalid transaction",
        -30 => "Merchant is not enabled",
        -33 => "Account blocked",
        -40 => "Invalid request type",
        -41 => "Invalid authority",
        -42 => "Invalid amount",
        -54 => "Invalid authority",
        _ => $"Error code: {code}"
    };

    #region ZarinPal contracts

    /// <summary>The attempt request ZarinPal expects.</summary>
    private sealed class ZarinPalRequestDto
    {
        [JsonPropertyName("merchant_id")]
        public string MerchantId { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public long Amount { get; set; }

        /// <summary>Currency of <see cref="Amount"/>; <c>IRT</c> declares it is Toman.</summary>
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "IRT";

        [JsonPropertyName("callback_url")]
        public string CallbackUrl { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string? Email { get; set; }

        [JsonPropertyName("mobile")]
        public string? Mobile { get; set; }
    }

    /// <summary>The attempt answer.</summary>
    private sealed class ZarinPalResponseDto
    {
        [JsonPropertyName("data")]
        public ZarinPalResponseData? Data { get; set; }
    }

    /// <summary>The handle of a started attempt.</summary>
    private sealed class ZarinPalResponseData
    {
        [JsonPropertyName("authority")]
        public string Authority { get; set; } = string.Empty;

        [JsonPropertyName("fee")]
        public int Fee { get; set; }
    }

    /// <summary>The verification request ZarinPal expects.</summary>
    private sealed class ZarinPalVerifyDto
    {
        [JsonPropertyName("merchant_id")]
        public string MerchantId { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public long Amount { get; set; }

        [JsonPropertyName("authority")]
        public string Authority { get; set; } = string.Empty;
    }

    /// <summary>The verification answer.</summary>
    private sealed class ZarinPalVerifyResponseDto
    {
        [JsonPropertyName("data")]
        public ZarinPalVerifyData? Data { get; set; }
    }

    /// <summary>The settled amount and its reference.</summary>
    private sealed class ZarinPalVerifyData
    {
        [JsonPropertyName("code")]
        public int Code { get; set; }

        [JsonPropertyName("ref_id")]
        public long RefId { get; set; }

        [JsonPropertyName("card_pan")]
        public string CardPan { get; set; } = string.Empty;
    }

    #endregion
}

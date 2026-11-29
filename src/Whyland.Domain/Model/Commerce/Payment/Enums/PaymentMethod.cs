namespace Whyland.Domain.Model.Commerce.Payment.Enums;

/// <summary>
/// Supported payment methods (s9.8). ZarinPal is integrated against the provider's API (the sandbox by
/// default); the direct bank gateway and SnappPay are displayed but settled by the demo gateway.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethod
{
    /// <summary>
    /// Direct bank gateway (display-only: settled by the in-process demo gateway).
    /// </summary>
    BankGateway = 0,

    /// <summary>
    /// ZarinPal payment provider, opened and verified through its API (sandbox by default).
    /// </summary>
    ZarinPal = 1,

    /// <summary>
    /// SnappPay payment provider (display-only: settled by the in-process demo gateway).
    /// </summary>
    SnappPay = 2
}

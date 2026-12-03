namespace Whyland.Application.Common.Options;

/// <summary>
/// Strongly-typed options for the checkout and payment flow (s9.6.1, s13.4).
/// Bound from the "Payment" configuration section.
/// </summary>
public sealed class PaymentOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Payment";

    /// <summary>Provider selected in configuration: <c>Simulated</c> or <c>ZarinPal</c>.</summary>
    public string Provider { get; set; } = "ZarinPal";

    /// <summary>
    /// How long a created order stays payable before the pending window closes (s9.6.1).
    /// </summary>
    public int PendingOrderExpirationMinutes { get; set; } = 30;

    /// <summary>
    /// How often the background worker sweeps expired pending orders, in seconds (s9.6.1).
    /// </summary>
    public int ExpirationSweepIntervalSeconds { get; set; } = 60;

    /// <summary>
    /// Maximum number of expired orders loaded per database query during one sweep batch.
    /// </summary>
    public int ExpirationBatchSize { get; set; } = 100;

    /// <summary>
    /// Base path of the built-in simulated gateway page. The gateway redirects the browser to
    /// <c>{SimulatorUrl}/{authority}</c>, where the person chooses success or failure.
    /// </summary>
    public string SimulatorUrl { get; set; } = "/Checkout/Simulate";

    /// <summary>Description sent to the gateway with every payment request.</summary>
    public string Description { get; set; } = "خرید دوره در وایلند";
}

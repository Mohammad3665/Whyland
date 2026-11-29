namespace Whyland.Web.Common.Options;

/// <summary>
/// Request ceilings for the sensitive endpoints (s8.4.4, s2.9).
/// </summary>
/// <remarks>
/// Bound from the <c>RateLimiting</c> section so a deployment can tighten the limits without a code
/// change. Each policy is a fixed window; the windows are intentionally short so a legitimate person
/// who mistypes a code is not locked out for the rest of the day.
/// </remarks>
public sealed class RateLimitingOptions
{
    /// <summary>Name of the configuration section these options bind to.</summary>
    public const string SectionName = "RateLimiting";

    /// <summary>Ceiling for the sign-in and registration endpoints (code request, verify, password).</summary>
    public RateLimitPolicyOptions Auth { get; set; } = new() { PermitLimit = 20, WindowSeconds = 60 };

    /// <summary>Ceiling for playback and download requests, which are per-object but easy to loop.</summary>
    public RateLimitPolicyOptions Media { get; set; } = new() { PermitLimit = 120, WindowSeconds = 60 };

    /// <summary>
    /// Ceiling for coupon attempts at checkout, so a code cannot be discovered by guessing (s9.4.14,
    /// s13.3).
    /// </summary>
    public RateLimitPolicyOptions Coupon { get; set; } = new() { PermitLimit = 20, WindowSeconds = 60 };
}

/// <summary>One fixed-window limit: how many requests, over how many seconds.</summary>
public sealed class RateLimitPolicyOptions
{
    /// <summary>Requests allowed inside one window.</summary>
    public int PermitLimit { get; set; } = 20;

    /// <summary>Length of the window in seconds.</summary>
    public int WindowSeconds { get; set; } = 60;
}

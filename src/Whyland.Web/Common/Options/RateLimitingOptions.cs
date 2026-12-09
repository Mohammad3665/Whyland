namespace Whyland.Web.Common.Options;

/// <summary>Request ceilings for the sensitive endpoints.</summary>
public sealed class RateLimitingOptions
{
    /// <summary>Name of the configuration section these options bind to.</summary>
    public const string SectionName = "RateLimiting";

    /// <summary>Ceiling for the sign-in and registration endpoints (code request, verify, password).</summary>
    public RateLimitPolicyOptions Auth { get; set; } = new() { PermitLimit = 20, WindowSeconds = 60 };

    /// <summary>Ceiling for playback and download requests, which are per-object but easy to loop.</summary>
    public RateLimitPolicyOptions Media { get; set; } = new() { PermitLimit = 120, WindowSeconds = 60 };

    /// <summary>Ceiling for coupon attempts at checkout, so a code cannot be discovered by guessing.</summary>
    public RateLimitPolicyOptions Coupon { get; set; } = new() { PermitLimit = 20, WindowSeconds = 60 };

    /// <summary>Ceiling for opening new support tickets (default: 5 tickets per hour per user).</summary>
    public RateLimitPolicyOptions TicketCreate { get; set; } = new() { PermitLimit = 5, WindowSeconds = 3600 };

    /// <summary>Ceiling for sending replies on support tickets (default: 20 replies per minute per user).</summary>
    public RateLimitPolicyOptions TicketReply { get; set; } = new() { PermitLimit = 20, WindowSeconds = 60 };
}

/// <summary>One fixed-window limit: how many requests, over how many seconds.</summary>
public sealed class RateLimitPolicyOptions
{
    /// <summary>Requests allowed inside one window.</summary>
    public int PermitLimit { get; set; } = 20;

    /// <summary>Length of the window in seconds.</summary>
    public int WindowSeconds { get; set; } = 60;
}

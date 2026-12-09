using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Whyland.Web.Common.Options;

namespace Whyland.Web.Common.Extensions;

/// <summary>Request throttling for the endpoints an attacker can afford to loop.</summary>
public static class RateLimitingExtensions
{
    /// <summary>Policy name for the sign-in, registration and password endpoints.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>Policy name for playback and protected downloads.</summary>
    public const string MediaPolicy = "media";

    /// <summary>Policy name for the coupon attempts at checkout.</summary>
    public const string CouponPolicy = "coupon";

    /// <summary>Policy name for opening new support tickets.</summary>
    public const string TicketCreatePolicy = "ticket-create";

    /// <summary>Policy name for posting support ticket replies.</summary>
    public const string TicketReplyPolicy = "ticket-reply";

    /// <summary>Registers the limiter and its two named policies, reading the ceilings from configuration.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Source of the <c>RateLimiting</c> section.</param>
    /// <returns>The same service collection, so registrations can be chained.</returns>
    public static IServiceCollection AddWhylandRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(RateLimitingOptions.SectionName);
        var options = section.Get<RateLimitingOptions>() ?? new RateLimitingOptions();

        services.Configure<RateLimitingOptions>(section);

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            limiter.AddPolicy(
                AuthPolicy,
                context => Partition(context, options.Auth));

            limiter.AddPolicy(
                MediaPolicy,
                context => Partition(context, options.Media));

            limiter.AddPolicy(
                CouponPolicy,
                context => Partition(context, options.Coupon));

            limiter.AddPolicy(
                TicketCreatePolicy,
                context => Partition(context, options.TicketCreate));

            limiter.AddPolicy(
                TicketReplyPolicy,
                context => Partition(context, options.TicketReply));

            // The default rejection body is empty; the sign-in page's JavaScript reads a
            // {isSuccess, message} envelope, so an empty 429 would show the generic network error
            // instead of telling the person to wait.
            limiter.OnRejected = async (rejected, cancellationToken) =>
            {
                rejected.HttpContext.Response.ContentType = "application/json; charset=utf-8";
                rejected.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                await rejected.HttpContext.Response.WriteAsync(
                    "{\"isSuccess\":false,\"message\":\"تعداد درخواست‌ها بیش از حد مجاز است. لطفاً کمی بعد دوباره تلاش کنید.\"}",
                    cancellationToken);
            };
        });

        return services;
    }

    /// <summary>Builds one fixed-window partition, keyed by the signed-in user when there is one and by the client address otherwise.</summary>
    /// <param name="context">The request being limited.</param>
    /// <param name="options">Ceiling and window for this policy.</param>
    /// <returns>The fixed-window partition for the request.</returns>
    private static RateLimitPartition<string> Partition(HttpContext context, RateLimitPolicyOptions options)
    {
        // The user id is stable across devices, so a signed-in caller cannot multiply the budget by
        // opening new tabs or rotating addresses. Anonymous traffic can only be keyed by address.
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var key = string.IsNullOrEmpty(userId)
            ? $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}"
            : $"user:{userId}";

        return RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, options.PermitLimit),
                Window = TimeSpan.FromSeconds(Math.Max(1, options.WindowSeconds)),
                // Never queue: waiting is worse than an honest 429 for a code request.
                QueueLimit = 0,
                AutoReplenishment = true,
            });
    }
}

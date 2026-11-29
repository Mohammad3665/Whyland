using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Whyland.Web.Common.Options;

namespace Whyland.Web.Common.Extensions;

/// <summary>
/// Request throttling for the endpoints an attacker can afford to loop (s8.4.4).
/// </summary>
/// <remarks>
/// The limits are fixed windows per caller, not per endpoint: someone refreshing a course page should
/// not consume the budget that belongs to their sign-in attempts, so the policies are separate and
/// each endpoint family picks one with <c>[EnableRateLimiting]</c>.
/// </remarks>
public static class RateLimitingExtensions
{
    /// <summary>Policy name for the sign-in, registration and password endpoints.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>Policy name for playback and protected downloads.</summary>
    public const string MediaPolicy = "media";

    /// <summary>Policy name for the coupon attempts at checkout (s9.4.14, s13.3).</summary>
    public const string CouponPolicy = "coupon";

    /// <summary>
    /// Registers the limiter and its two named policies, reading the ceilings from configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Source of the <c>RateLimiting</c> section.</param>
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

    /// <summary>
    /// Builds one fixed-window partition, keyed by the signed-in user when there is one and by the
    /// client address otherwise.
    /// </summary>
    /// <param name="context">The request being limited.</param>
    /// <param name="options">Ceiling and window for this policy.</param>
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

using Microsoft.Extensions.Options;
using Serilog.Events;
using Whyland.Web.Common.Middleware;
using Whyland.Web.Common.Options;
using Whyland.Web.Common.Support;

namespace Whyland.Web.Common.Extensions;

/// <summary>Middleware pipeline helpers for the web application.</summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>Configures the HTTP request pipeline: error pages, browser-hardening headers, Serilog request logging, static files, rate limiting, HTTPS redirection, authentication/authorization and the MVC/Razor Pages routing plus the operational probes.</summary>
    /// <param name="app">The web application whose pipeline is configured.</param>
    /// <returns>The same pipeline builder, so the next middleware can be added.</returns>
    public static async Task<IApplicationBuilder> UseApplicationMiddlewares(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            app.UseHsts();

        // Before everything else: these headers must ride on error pages and rejected requests too.
        app.UseMiddleware<SecurityHeadersMiddleware>();

        // The path is logged without its query string: password reset links carry a live single-use
        // token there, and the log pipeline must not accumulate credentials.
        var slowRequestThreshold = app.Services
            .GetRequiredService<IOptions<ObservabilityOptions>>()
            .Value.SlowRequestThresholdMs;

        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate =
                "HTTP {RequestMethod} {SafePath} responded {StatusCode} in {Elapsed:0.0000} ms";

            // A slow endpoint is a warn line an operator can alert on without opening a dashboard
            //; everything else stays informational.
            options.GetLevel = (_, elapsedMilliseconds, exception) =>
                exception is not null || elapsedMilliseconds > slowRequestThreshold
                    ? LogEventLevel.Warning
                    : LogEventLevel.Information;

            options.EnrichDiagnosticContext = (enricher, httpContext) =>
            {
                enricher.Set("SafePath", httpContext.Request.Path.ToString());

                // TraceId is what links a log line to its trace in Tempo.
                if (Activity.Current is { } activity)
                {
                    enricher.Set("TraceId", activity.TraceId.ToHexString());
                    enricher.Set("SpanId", activity.SpanId.ToHexString());
                }

                var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(userId))
                    enricher.Set("UserId", userId);
            };
        });

        // Error pages are chosen per request (public vs panel) and re-executed through the rest of the
        // pipeline, so they are real pages with the right layout and the original status code
        //. Placed before static files so a missing asset URL answers with a page too.
        app.UseMiddleware<ErrorPagesMiddleware>();

        // The protected media root holds episode videos and attachments. Static serving must never
        // reach it: files are only readable through /media endpoints after the access check. The guard
        // sits before UseStaticFiles so nothing is served on a cache miss either.
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments(
                    "/uploads/media",
                    StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next();
        });

        app.UseStaticFiles();
        app.UseHttpsRedirection();

        // Metrics count every request, including the ones that never reach routing.
        app.UseWhylandObservability();

        app.UseMiddleware<SlowRequestTelemetryMiddleware>();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapStaticAssets();

        // Probes and metrics are anonymous endpoints of their own, not pages.
        app.MapWhylandOperationalEndpoints();
        app.MapHub<SupportHub>("/hubs/support");
        app.MapRazorPages().WithStaticAssets();

        app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

        return app;
    }
}

namespace Whyland.Web.Common.Middleware;

/// <summary>
/// Sets the browser-hardening headers on every response (s8.4.3).
/// </summary>
/// <remarks>
/// <para>
/// The headers are written before the rest of the pipeline runs, so they are present on error pages
/// and on rejected requests too — the responses most likely to be probed.
/// </para>
/// <para>
/// A Content-Security-Policy is deliberately not set here: both layouts ship inline bootstrap
/// scripts and third-party bundles whose allowed origins would have to be enumerated first, and a
/// policy that is wrong in the strict direction breaks the panel. It belongs to its own task once
/// the public site's script inventory is final.
/// </para>
/// </remarks>
/// <param name="next">The remainder of the pipeline.</param>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    /// <summary>Writes the headers and continues the pipeline.</summary>
    /// <param name="context">The current request.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        // A response whose declared type is wrong must not be sniffed into something executable.
        headers.XContentTypeOptions = "nosniff";
        // No page of this application is designed to live inside a frame of another site.
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";

        await next(context);
    }
}

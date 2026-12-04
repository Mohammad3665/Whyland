namespace Whyland.Web.Common.Middleware;

/// <summary>Sets the browser-hardening headers on every response.</summary>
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

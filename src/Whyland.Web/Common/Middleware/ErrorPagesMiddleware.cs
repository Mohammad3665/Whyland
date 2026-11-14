namespace Whyland.Web.Common.Middleware;

/// <summary>
/// Renders the error pages of s13.7 for both rooms of the application, and logs the failures that
/// would otherwise leave a bare status code (s14.2).
/// </summary>
/// <remarks>
/// <para>
/// It replaces the built-in <c>UseExceptionHandler</c>/<c>UseStatusCodePagesWithReExecute</c> pair for
/// one reason: the target page depends on the original path, and the built-in status-code middleware
/// takes its path at startup. A <c>UseWhen</c> branch cannot do it either — the branch's terminal is
/// not the main pipeline, so a re-execution started inside the branch never reaches routing and the
/// admin error page would answer 404 instead of rendering.
/// </para>
/// <para>
/// Re-execution is done by invoking the rest of the pipeline again with a new path, so the page is a
/// normal Razor Page/MVC action with its own layout, and the response keeps the original status
/// code. The original path is what decides the target; that is why the decision happens here and not
/// in the page.
/// </para>
/// </remarks>
/// <param name="next">The remainder of the pipeline.</param>
/// <param name="logger">Records the exception that produced the 500.</param>
/// <param name="environment">Exceptions are only swallowed outside development.</param>
public sealed class ErrorPagesMiddleware(
    RequestDelegate next,
    ILogger<ErrorPagesMiddleware> logger,
    IWebHostEnvironment environment)
{
    private const string AdminPrefix = "/Admin";
    private const string PublicErrorPath = "/Home/Error";
    private const string AdminErrorPath = "/Admin/Error";
    private const string PublicStatusCodePath = "/Home/StatusCode";
    private const string AdminStatusCodePath = "/Admin/StatusCode";

    /// <summary>Runs the pipeline and, on an error nobody handled, re-executes it into an error page.</summary>
    /// <param name="context">The current request.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        if (environment.IsDevelopment())
        {
            // Development keeps the developer exception page: a friendly 500 must never hide the
            // stack trace from the person who is about to fix it.
            await next(context);
        }
        else
        {
            try
            {
                await next(context);
            }
            catch (Exception exception)
            {
                if (context.Response.HasStarted)
                    throw;

                logger.LogError(
                    exception,
                    "Unhandled exception while processing {Method} {Path}",
                    context.Request.Method,
                    context.Request.Path);

                await ReExecuteAsync(
                    context,
                    IsAdmin(context.Request.Path) ? AdminErrorPath : PublicErrorPath,
                    StatusCodes.Status500InternalServerError,
                    queryString: QueryString.Empty);

                return;
            }
        }

        if (!ShouldRenderStatusPage(context))
            return;

        var statusCode = context.Response.StatusCode;

        await ReExecuteAsync(
            context,
            IsAdmin(context.Request.Path) ? AdminStatusCodePath : PublicStatusCodePath,
            statusCode,
            new QueryString($"?code={statusCode}"));
    }

    /// <summary>Whether the failed response deserves an HTML page rather than staying empty.</summary>
    /// <param name="context">The request that produced the status code.</param>
    private static bool ShouldRenderStatusPage(HttpContext context)
    {
        var response = context.Response;
        var request = context.Request;

        if (response.HasStarted)
            return false;

        if (response.StatusCode is < 400 or > 599)
            return false;

        // Probes and metrics report their own status through their own body.
        if (request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase) ||
            request.Path.StartsWithSegments("/metrics", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Media endpoints answer a player, not a reader: an HTML page there is noise in a console.
        if (request.Path.StartsWithSegments("/media", StringComparison.OrdinalIgnoreCase) ||
            request.Path.StartsWithSegments("/uploads/media", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // The admin tables call their handlers with fetch and parse JSON; an HTML page would be a
        // parse error in the page instead of the envelope the script already knows how to show.
        if (request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase))
            return false;

        return !string.Equals(
            request.Headers.XRequestedWith,
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Whether the original request belonged to the admin panel.</summary>
    /// <param name="path">The path that failed.</param>
    private static bool IsAdmin(PathString path) =>
        path.StartsWithSegments(AdminPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Re-runs the rest of the pipeline for an error page while keeping the original status code.
    /// </summary>
    /// <param name="context">The current request.</param>
    /// <param name="path">The error page to render.</param>
    /// <param name="statusCode">The status code the response must keep.</param>
    /// <param name="queryString">Arguments for the page, e.g. <c>?code=404</c>.</param>
    private async Task ReExecuteAsync(
        HttpContext context,
        string path,
        int statusCode,
        QueryString queryString)
    {
        var originalPath = context.Request.Path;

        context.Response.StatusCode = statusCode;
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = path;
        context.Request.QueryString = queryString;

        // The rest of the pipeline decides what the page looks like; the status stays as the failure
        // left it so a crawler or a monitor still sees the 404/500 it came for.
        await next(context);

        // Restored for anything that reads the request after this middleware (request logging, the
        // Serilog enricher) so the log names the URL the caller actually asked for.
        context.Request.Path = originalPath;
    }
}

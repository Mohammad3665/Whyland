namespace Whyland.Web.Areas.Admin.Pages;

/// <summary>
/// The panel's 500 page (s13.7.4).
/// </summary>
/// <remarks>
/// Anonymous on purpose: the request that failed may have failed while resolving the signed-in
/// account, and an error page that demands the very permission the failure broke would loop. No
/// exception text or stack trace reaches the browser — only the correlation id.
/// </remarks>
[AllowAnonymous]
public class ErrorModel : PageModel
{
    /// <summary>The trace identifier an operator can search the logs for.</summary>
    public string TraceId { get; private set; } = string.Empty;

    /// <summary>Captures the correlation id for the view.</summary>
    public void OnGet()
    {
        TraceId = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
    }
}

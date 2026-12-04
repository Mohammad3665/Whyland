namespace Whyland.Web.Areas.Admin.Pages;

/// <summary>The panel's 500 page.</summary>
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

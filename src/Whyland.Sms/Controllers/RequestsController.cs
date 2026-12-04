namespace Whyland.Sms.Controllers;

/// <summary>The inbound-call audit table. Every API call is recorded here, including the rejected ones, which is what makes a failed OTP request explainable after the fact.</summary>
/// <param name="store">In-memory request store.</param>
public class RequestsController(ISmsStore store) : PanelController
{
    /// <summary>Lists requests, newest first.</summary>
    /// <param name="recipient">The recipient.</param>
    /// <param name="status">The status filter.</param>
    /// <param name="limit">The limit.</param>
    /// <returns>The rendered view.</returns>
    public IActionResult Index(string? recipient, string? status, int? limit)
    {
        var take = Math.Clamp(limit ?? PanelLimits.DefaultListSize, 1, PanelLimits.MaxListSize);

        return View(new RequestListViewModel(
            store.ListRequests(recipient, status, take),
            recipient,
            status,
            take));
    }

    /// <summary>Shows one request with its raw payload.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <returns>The request detail page with its raw payload.</returns>
    public IActionResult Details(Guid id) =>
        store.FindRequest(id) is { } request ? View(request) : NotFound();
}

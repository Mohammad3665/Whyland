namespace Whyland.Sms.Controllers;

/// <summary>The delivered-message table: what the simulator accepted, for whom, and the exact text.</summary>
/// <param name="store">In-memory message store.</param>
public class MessagesController(ISmsStore store) : PanelController
{
    /// <summary>Lists messages, newest first, with the same filters the API exposes.</summary>
    /// <param name="recipient">The recipient.</param>
    /// <param name="status">The status filter.</param>
    /// <param name="limit">The limit.</param>
    /// <returns>The rendered view.</returns>
    public IActionResult Index(string? recipient, string? status, int? limit)
    {
        var take = Math.Clamp(limit ?? PanelLimits.DefaultListSize, 1, PanelLimits.MaxListSize);

        return View(new MessageListViewModel(
            store.ListMessages(recipient, status, null, take),
            recipient,
            status,
            take));
    }

    /// <summary>Shows one message with its failure detail, if any.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <returns>The message detail page.</returns>
    public IActionResult Details(string id) =>
        store.FindMessage(id) is { } message ? View(message) : NotFound();
}

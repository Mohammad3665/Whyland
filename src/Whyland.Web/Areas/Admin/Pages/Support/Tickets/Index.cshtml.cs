using Whyland.Application.Features.Admin.Support.Tickets;
using Whyland.Domain.Model.Support.Ticket.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Support.Tickets;

/// <summary>Admin support inbox DataTable page («صندوق تیکت‌های پشتیبانی»).</summary>
[HasPermission(Permissions.Tickets.View)]
public sealed class SupportTicketsModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Whether the signed-in operator may soft-delete tickets.</summary>
    public bool CanDelete { get; private set; }

    /// <summary>Renders the inbox scaffold.</summary>
    public async Task OnGetAsync()
    {
        CanDelete = await DenyUnlessAsync(Permissions.Tickets.Delete) is null;
    }

    /// <summary>Returns one server-side DataTable page of support tickets.</summary>
    /// <param name="filter">DataTable paging, sort, and search payload.</param>
    /// <param name="filters">Generic filter conditions.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter,
        List<FilterCondition>? filters,
        CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetTicketsForDataTableQuery(filter, filters), ct);
        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns filterable field definitions for the generic filter picker.</summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetTicketFilterFieldsQuery(), ct);
        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Soft-deletes a ticket into the admin trash.</summary>
    /// <param name="id">Ticket GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostDeleteAsync([FromForm] TicketId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.Delete)
        ?? ToJson(await dispatcher.Send(new DeleteTicketCommand(id), ct));
}

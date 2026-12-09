using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Support.Tickets.Trash;
using Whyland.Domain.Model.Support.Ticket.Enums;
using Whyland.Domain.Model.Support.Ticket.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Support.Tickets;

/// <summary>Admin trash page for soft-deleted support tickets.</summary>
[HasPermission(Permissions.Tickets.Delete)]
public sealed class TicketTrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page; rows are loaded via <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet() { }

    /// <summary>Returns soft-deleted tickets as JSON for the trash DataTable.</summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedTicketsQuery(), ct);
        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns filterable fields for the generic filter picker.</summary>
    public IActionResult OnGetFields() =>
        new JsonResult(new
        {
            isSuccess = true,
            data = new[]
            {
                new FilterFieldDto("subject", "عنوان تیکت", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("number", "شماره تیکت", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("customerName", "نام کاربر", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("departmentName", "نام دپارتمان", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("topicTitle", "عنوان موضوع", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("status", "وضعیت", "enum", FilterFieldCatalog.List, [.. Enum.GetNames<TicketStatus>()]),
                new FilterFieldDto("deletedByName", "نام حذف‌کننده", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    /// <summary>Restores a soft-deleted ticket.</summary>
    /// <param name="id">Ticket GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] TicketId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.Delete)
        ?? ToJson(await dispatcher.Send(new RestoreTicketCommand(id), ct));

    /// <summary>Permanently purges a soft-deleted ticket and its stored attachment files.</summary>
    /// <param name="id">Ticket GUID.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] TicketId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.Delete)
        ?? ToJson(await dispatcher.Send(new PurgeTicketCommand(id), ct));
}

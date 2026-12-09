using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Support.Departments;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Support.Departments;

/// <summary>Admin page for managing support departments («دپارتمان‌های پشتیبانی»).</summary>
[HasPermission(Permissions.Tickets.DepartmentManage)]
public sealed class DepartmentsModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page shell; rows load via <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet() { }

    /// <summary>Returns all live support departments for the client DataTable.</summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetTicketDepartmentsQuery(), ct);
        if (result.IsFailure)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
        }

        var items = result.Data!;
        return new JsonResult(new DataTableResult<Whyland.Shared.Dtos.Support.TicketDepartmentListItemDto>
        {
            Draw = "1",
            RecordsTotal = items.Count,
            RecordsFiltered = items.Count,
            Data = items.ToList(),
        });
    }

    /// <summary>Returns filterable field definitions for the generic filter picker.</summary>
    public IActionResult OnGetFields() =>
        new JsonResult(new
        {
            isSuccess = true,
            data = new[]
            {
                new FilterFieldDto("name", "نام دپارتمان", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("description", "توضیحات راهنما", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("displayOrder", "ترتیب نمایش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("topicCount", "تعداد موضوعات", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("openTicketCount", "تیکت‌های باز", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("isActive", "وضعیت", "boolean", FilterFieldCatalog.Equality, ["true", "false"]),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("updatedAt", "آخرین ویرایش", "date", FilterFieldCatalog.Range),
            },
        });

    /// <summary>Persists the visual drag &amp; drop ordering (?handler=Reorder).</summary>
    /// <param name="rows">The reordered rows in visual order; only the ids matter.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostReorderAsync(
        [FromBody] List<ReorderDepartmentRow> rows, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(
            new ReorderTicketDepartmentsCommand(rows.Select(r => r.Id).ToList()), ct));

    /// <summary>Creates a new support department.</summary>
    /// <param name="command">Submitted department fields.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostCreateAsync(CreateTicketDepartmentCommand command, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(command, ct));

    /// <summary>Updates an existing support department.</summary>
    /// <param name="command">Submitted department fields including id.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostUpdateAsync(UpdateTicketDepartmentCommand command, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(command, ct));

    /// <summary>Soft-deletes a support department.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostDeleteAsync([FromForm] TicketDepartmentId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(new DeleteTicketDepartmentCommand(id), ct));

    /// <summary>Reorder payload sent by the client (RowReorder saves visual order).</summary>
    /// <param name="Id">The department identifier.</param>
    /// <param name="DisplayOrder">The visual order displayed by the badge.</param>
    public sealed record ReorderDepartmentRow(TicketDepartmentId Id, int DisplayOrder);
}

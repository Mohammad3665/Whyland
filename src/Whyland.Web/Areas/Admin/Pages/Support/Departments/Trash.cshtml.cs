using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Support.Departments.Trash;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Support.Departments;

/// <summary>Admin trash page for restoring or permanently purging soft-deleted support departments.</summary>
[HasPermission(Permissions.Tickets.DepartmentManage)]
public sealed class DepartmentTrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page; rows are loaded via <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet() { }

    /// <summary>Returns soft-deleted departments as JSON for the trash DataTable.</summary>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedTicketDepartmentsQuery(), ct);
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
                new FilterFieldDto("name", "نام دپارتمان", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("description", "توضیحات راهنما", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("displayOrder", "ترتیب نمایش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedByName", "نام حذف‌کننده", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    /// <summary>Restores a soft-deleted department.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] TicketDepartmentId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(new RestoreTicketDepartmentCommand(id), ct));

    /// <summary>Permanently purges an unreferenced soft-deleted department.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] TicketDepartmentId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(new PurgeTicketDepartmentCommand(id), ct));
}

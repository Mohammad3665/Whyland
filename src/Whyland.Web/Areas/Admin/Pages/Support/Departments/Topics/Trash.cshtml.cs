using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Support.Departments;
using Whyland.Application.Features.Admin.Support.Topics.Trash;
using Whyland.Domain.Model.Support.Common.Enums;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Domain.Model.Support.TicketTopic.Identifiers;
using Whyland.Shared.Dtos.Support;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Support.Departments.Topics;

/// <summary>Admin trash page for soft-deleted support topics of one department.</summary>
[HasPermission(Permissions.Tickets.DepartmentManage)]
public sealed class DepartmentTopicsTrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Parent department header.</summary>
    public TicketDepartmentDto Department { get; private set; } = null!;

    /// <summary>Loads the parent department header.</summary>
    /// <param name="departmentId">Parent department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetAsync([FromQuery] long departmentId, CancellationToken ct)
    {
        if (departmentId <= 0)
            return RedirectToPage("/Support/Departments/Index");

        var deptResult = await dispatcher.Send(new GetTicketDepartmentByIdQuery(TicketDepartmentId.From(departmentId)), ct);
        if (deptResult.IsFailure || deptResult.Data is null)
            return RedirectToPage("/Support/Departments/Index");

        Department = deptResult.Data;
        return Page();
    }

    /// <summary>Returns soft-deleted topics of <paramref name="departmentId"/>.</summary>
    /// <param name="departmentId">Parent department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetRowsAsync([FromQuery] long departmentId, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedTicketTopicsQuery(TicketDepartmentId.From(departmentId)), ct);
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
                new FilterFieldDto("title", "عنوان موضوع", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("departmentName", "نام دپارتمان", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("priority", "اولویت پیش‌فرض", "enum", FilterFieldCatalog.List, [.. Enum.GetNames<TicketPriority>()]),
                new FilterFieldDto("displayOrder", "ترتیب نمایش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedByName", "نام حذف‌کننده", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    /// <summary>Restores a soft-deleted topic.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] TicketTopicId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(new RestoreTicketTopicCommand(id), ct));

    /// <summary>Permanently purges an unreferenced soft-deleted topic.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] TicketTopicId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(new PurgeTicketTopicCommand(id), ct));
}

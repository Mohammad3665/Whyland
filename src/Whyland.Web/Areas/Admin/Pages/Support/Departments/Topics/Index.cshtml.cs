using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Support.Departments;
using Whyland.Application.Features.Admin.Support.Topics;
using Whyland.Domain.Model.Support.Common.Enums;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Domain.Model.Support.TicketTopic.Identifiers;
using Whyland.Shared.Dtos.Support;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Support.Departments.Topics;

/// <summary>Admin page for managing dynamic support topics and their default priorities under a single department.</summary>
[HasPermission(Permissions.Tickets.DepartmentManage)]
public sealed class DepartmentTopicsModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Parent department header shown on the page.</summary>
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

    /// <summary>Returns live topics belonging to <paramref name="departmentId"/>.</summary>
    /// <param name="departmentId">Parent department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetRowsAsync([FromQuery] long departmentId, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetTicketTopicsByDepartmentQuery(TicketDepartmentId.From(departmentId)), ct);
        if (result.IsFailure)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
        }

        var items = result.Data!;
        return new JsonResult(new DataTableResult<TicketTopicListItemDto>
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
                new FilterFieldDto("title", "عنوان موضوع", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("priority", "اولویت پیش‌فرض", "enum", FilterFieldCatalog.List, [.. Enum.GetNames<TicketPriority>()]),
                new FilterFieldDto("displayOrder", "ترتیب نمایش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("openTicketCount", "تیکت‌های باز", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("isActive", "وضعیت", "boolean", FilterFieldCatalog.Equality, ["true", "false"]),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
            },
        });

    /// <summary>Persists the visual drag &amp; drop ordering (?handler=Reorder).</summary>
    /// <param name="departmentId">Parent department identifier.</param>
    /// <param name="rows">The reordered rows in visual order; only the ids matter.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostReorderAsync(
        [FromQuery] long departmentId,
        [FromBody] List<ReorderTopicRow> rows,
        CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(
            new ReorderTicketTopicsCommand(
                TicketDepartmentId.From(departmentId),
                rows.Select(r => r.Id).ToList()),
            ct));

    /// <summary>Creates a new topic with its default priority under the department.</summary>
    /// <param name="departmentId">Owning department identifier.</param>
    /// <param name="title">Topic title.</param>
    /// <param name="priority">Default priority.</param>
    /// <param name="isActive">Active flag.</param>
    /// <param name="displayOrder">Display order.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostCreateAsync(
        [FromForm] long departmentId,
        [FromForm] string title,
        [FromForm] int priority,
        [FromForm] bool isActive,
        [FromForm] int displayOrder,
        CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(
            new CreateTicketTopicCommand(
                TicketDepartmentId.From(departmentId),
                title,
                (TicketPriority)priority,
                isActive,
                displayOrder),
            ct));

    /// <summary>Updates an existing topic and its default priority.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="title">Topic title.</param>
    /// <param name="priority">Default priority.</param>
    /// <param name="isActive">Active flag.</param>
    /// <param name="displayOrder">Display order.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostUpdateAsync(
        [FromForm] long id,
        [FromForm] string title,
        [FromForm] int priority,
        [FromForm] bool isActive,
        [FromForm] int displayOrder,
        CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(
            new UpdateTicketTopicCommand(
                TicketTopicId.From(id),
                title,
                (TicketPriority)priority,
                isActive,
                displayOrder),
            ct));

    /// <summary>Soft-deletes a topic.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostDeleteAsync([FromForm] TicketTopicId id, CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.DepartmentManage)
        ?? ToJson(await dispatcher.Send(new DeleteTicketTopicCommand(id), ct));

    /// <summary>Reorder payload sent by the client (RowReorder saves visual order).</summary>
    /// <param name="Id">The topic identifier.</param>
    /// <param name="DisplayOrder">The visual order displayed by the badge.</param>
    public sealed record ReorderTopicRow(TicketTopicId Id, int DisplayOrder);
}

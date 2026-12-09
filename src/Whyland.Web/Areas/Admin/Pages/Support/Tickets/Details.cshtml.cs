using Whyland.Application.Features.Admin.Support.Tickets;
using Whyland.Application.Features.Support;
using Whyland.Application.Features.Support.Tickets.Queries.GetDepartmentOptions;
using Whyland.Domain.Model.Support.Common.Enums;
using Whyland.Domain.Model.Support.Ticket.Identifiers;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Domain.Model.Support.TicketTopic.Identifiers;
using Whyland.Shared.Dtos.Support;
using Whyland.Web.Common.Identity.Services;

namespace Whyland.Web.Areas.Admin.Pages.Support.Tickets;

/// <summary>Admin conversation thread and ticket management page («جزئیات و پاسخ تیکت»).</summary>
[HasPermission(Permissions.Tickets.View)]
public sealed class AdminTicketDetailsModel(
    IDispatcher dispatcher,
    ICurrentUserService currentUser,
    CurrentUserMenuService menuService,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Loaded ticket thread and customer metadata.</summary>
    public AdminTicketDetailsDto Ticket { get; private set; } = null!;

    /// <summary>Active departments and topics available for ticket transfer.</summary>
    public IReadOnlyList<TicketDepartmentWithTopicsOptionDto> DepartmentOptions { get; private set; } = [];

    /// <summary>Whether the signed-in operator holds <c>ticket.reply</c>.</summary>
    public bool CanReply { get; private set; }

    /// <summary>Loads the ticket thread and active department/topic options.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        var detailsResult = await dispatcher.Send(new GetAdminTicketDetailsQuery(TicketId.From(id)), ct);
        if (detailsResult.IsFailure || detailsResult.Data is null)
            return NotFound();

        Ticket = detailsResult.Data;
        CanReply = await DenyUnlessAsync(Permissions.Tickets.Reply) is null;

        if (CanReply)
        {
            var optionsResult = await dispatcher.Send(new GetSupportDepartmentOptionsQuery(), ct);
            DepartmentOptions = optionsResult.IsSuccess ? optionsResult.Data! : [];
        }

        return Page();
    }

    /// <summary>Appends a support agent reply with optional file attachments.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="body">Reply plain text.</param>
    /// <param name="attachments">Optional uploaded files.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostReplyAsync(
        Guid id,
        [FromForm] string body,
        [FromForm] List<IFormFile>? attachments,
        CancellationToken ct)
    {
        if (await DenyUnlessAsync(Permissions.Tickets.Reply) is { } denied)
            return denied;

        var staffId = currentUser.UserId;
        if (staffId is null)
            return StatusCode(StatusCodes.Status401Unauthorized);

        var menu = await menuService.GetAsync(User, ct);
        var staffName = menu?.FullName ?? "کارشناس پشتیبانی";

        var streams = new List<Stream>();
        try
        {
            var uploads = new List<TicketAttachmentUpload>();
            if (attachments is { Count: > 0 })
            {
                foreach (var file in attachments.Where(f => f.Length > 0))
                {
                    var stream = file.OpenReadStream();
                    streams.Add(stream);
                    uploads.Add(new TicketAttachmentUpload(stream, file.FileName, file.ContentType, file.Length));
                }
            }

            var result = await dispatcher.Send(
                new AddStaffTicketReplyCommand(
                    TicketId.From(id),
                    staffId.Value,
                    staffName,
                    body,
                    uploads),
                ct);

            if (result.IsFailure)
                return ToJson(result);

            return new JsonResult(new
            {
                isSuccess = true,
                data = result.Data,
                createdAtJalali = SupportDateText.JalaliDateTime(result.Data!.CreatedAt),
            });
        }
        finally
        {
            foreach (var s in streams)
                await s.DisposeAsync();
        }
    }

    /// <summary>Transfers the ticket to another department and topic, appending a system timeline notice.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="targetDepartmentId">Selected destination department.</param>
    /// <param name="targetTopicId">Selected destination topic.</param>
    /// <param name="overridePriority">Optional priority override.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostTransferAsync(
        Guid id,
        [FromForm] long targetDepartmentId,
        [FromForm] long targetTopicId,
        [FromForm] int? overridePriority,
        CancellationToken ct)
    {
        if (await DenyUnlessAsync(Permissions.Tickets.Reply) is { } denied)
            return denied;

        var staffId = currentUser.UserId;
        if (staffId is null)
            return StatusCode(StatusCodes.Status401Unauthorized);

        var menu = await menuService.GetAsync(User, ct);
        var staffName = menu?.FullName ?? "کارشناس پشتیبانی";

        var priority = overridePriority is >= 1 and <= 3 ? (TicketPriority?)overridePriority.Value : null;

        var result = await dispatcher.Send(
            new TransferTicketDepartmentCommand(
                TicketId.From(id),
                TicketDepartmentId.From(targetDepartmentId),
                TicketTopicId.From(targetTopicId),
                priority,
                staffId.Value,
                staffName),
            ct);

        if (result.IsFailure)
            return ToJson(result);

        return new JsonResult(new
        {
            isSuccess = true,
            data = result.Data,
            createdAtJalali = SupportDateText.JalaliDateTime(result.Data!.CreatedAt),
        });
    }

    /// <summary>Manually overrides the ticket priority.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="priority">New numeric priority.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostChangePriorityAsync(
        Guid id,
        [FromForm] int priority,
        CancellationToken ct) =>
        await DenyUnlessAsync(Permissions.Tickets.Reply)
        ?? ToJson(await dispatcher.Send(
            new ChangeTicketPriorityCommand(TicketId.From(id), (TicketPriority)priority),
            ct));

    /// <summary>Closes the ticket on behalf of support staff.</summary>
    /// <param name="id">Ticket GUID from the route.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IActionResult> OnPostCloseAsync(Guid id, CancellationToken ct)
    {
        if (await DenyUnlessAsync(Permissions.Tickets.Reply) is { } denied)
            return denied;

        var staffId = currentUser.UserId;
        if (staffId is null)
            return StatusCode(StatusCodes.Status401Unauthorized);

        return ToJson(await dispatcher.Send(new CloseAdminTicketCommand(TicketId.From(id), staffId.Value), ct));
    }
}

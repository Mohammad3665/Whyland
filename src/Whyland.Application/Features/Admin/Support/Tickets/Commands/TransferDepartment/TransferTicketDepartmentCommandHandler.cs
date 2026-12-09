using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;
using Whyland.Application.Features.Support;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="TransferTicketDepartmentCommand"/>.</summary>
public sealed class TransferTicketDepartmentCommandHandler(
    IUnitOfWork unitOfWork,
    ITicketNotifier notifier,
    TimeProvider timeProvider,
    ILogger<TransferTicketDepartmentCommandHandler> logger)
    : ICommandHandler<TransferTicketDepartmentCommand, TicketMessageItemDto>
{
    private const string CustomerFacingSupportName = "پشتیبانی وایلند";

    /// <inheritdoc />
    public async Task<Result<TicketMessageItemDto>> Handle(
        TransferTicketDepartmentCommand command,
        CancellationToken ct)
    {
        var ticket = await unitOfWork.TicketCommandRepository.GetByIdAsync(command.TicketId, ct);
        if (ticket is null)
            return TicketErrors.NotFound(command.TicketId);

        if (ticket.IsClosed)
            return TicketErrors.Closed();

        var targetDept = await unitOfWork.TicketDepartmentCommandRepository.GetByIdAsync(command.TargetDepartmentId, ct);
        if (targetDept is null)
            return TicketDepartmentErrors.NotFound(command.TargetDepartmentId);

        if (!targetDept.IsActive)
            return TicketDepartmentErrors.Inactive();

        var targetTopic = await unitOfWork.TicketTopicCommandRepository.GetByIdAsync(command.TargetTopicId, ct);
        if (targetTopic is null)
            return TicketTopicErrors.NotFound(command.TargetTopicId);

        if (!targetTopic.IsActive || targetTopic.DepartmentId != targetDept.Id)
            return TicketTopicErrors.InvalidForDepartment();

        var oldDepartment = await unitOfWork.TicketDepartmentQueryRepository.GetByIdAsync(ticket.DepartmentId, ct);
        var oldDeptName = oldDepartment?.Name ?? "قبلی";
        var effectivePriority = command.OverridePriority ?? targetTopic.Priority;

        var systemBody = ticket.DepartmentId == targetDept.Id
            ? $"موضوع این تیکت در واحد «{targetDept.Name}» به «{targetTopic.Title}» تغییر یافت."
            : $"این تیکت از واحد «{oldDeptName}» به واحد «{targetDept.Name}» (موضوع: {targetTopic.Title}) ارجاع داده شد.";

        var transferResult = ticket.ChangeDepartment(
            targetDept.Id,
            targetTopic.Id,
            effectivePriority,
            command.StaffId,
            systemBody);

        if (transferResult.IsFailure)
            return transferResult.Error;

        var systemMessage = transferResult.Data!;

        try
        {
            await unitOfWork.TicketCommandRepository.AddMessageAsync(systemMessage, ct);
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
                return TicketErrors.UpdateFailed();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Transferring ticket {TicketId} failed.", ticket.Id.Value);
            return TicketErrors.UpdateFailed();
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var msgCreatedAt = systemMessage.CreatedAt == default ? utcNow : systemMessage.CreatedAt;
        var staffName = string.IsNullOrWhiteSpace(command.StaffFullName)
            ? CustomerFacingSupportName
            : command.StaffFullName.Trim();

        var customerMessage = new TicketMessageItemDto(
            systemMessage.Id.Value,
            (int)systemMessage.Type,
            IsStaff: true,
            CustomerFacingSupportName,
            systemMessage.Body,
            msgCreatedAt,
            []);

        var staffMessage = customerMessage with { AuthorDisplayName = staffName };
        var lastJalali = SupportDateText.JalaliDateTime(ticket.LastMessageAt);
        var msgJalali = SupportDateText.JalaliDateTime(msgCreatedAt);

        var customerPush = new TicketThreadMessagePushDto(
            ticket.Id.Value,
            ticket.Number,
            (int)ticket.Status,
            (int)ticket.Priority,
            targetDept.Id.Value,
            targetDept.Name,
            targetTopic.Id.Value,
            targetTopic.Title,
            ticket.LastMessageAt,
            lastJalali,
            customerMessage,
            msgJalali);

        var staffPush = customerPush with { Message = staffMessage };

        await notifier.NotifyMessageAddedAsync(ticket.UserId, customerPush, staffPush, ct);

        return staffMessage;
    }
}

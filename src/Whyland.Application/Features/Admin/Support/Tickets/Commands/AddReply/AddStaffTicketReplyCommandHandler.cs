using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;
using Whyland.Application.Features.Support;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="AddStaffTicketReplyCommand"/>.</summary>
public sealed class AddStaffTicketReplyCommandHandler(
    IUnitOfWork unitOfWork,
    TicketAttachmentBatchStore attachmentStore,
    ITicketNotifier notifier,
    TimeProvider timeProvider,
    ILogger<AddStaffTicketReplyCommandHandler> logger)
    : ICommandHandler<AddStaffTicketReplyCommand, TicketMessageItemDto>
{
    private const string CustomerFacingSupportName = "پشتیبانی وایلند";

    /// <inheritdoc />
    public async Task<Result<TicketMessageItemDto>> Handle(
        AddStaffTicketReplyCommand command,
        CancellationToken ct)
    {
        var ticket = await unitOfWork.TicketCommandRepository.GetByIdAsync(command.TicketId, ct);
        if (ticket is null)
            return TicketErrors.NotFound(command.TicketId);

        if (ticket.IsClosed)
            return TicketErrors.Closed();

        var savedBatch = await attachmentStore.SaveBatchAsync(command.Attachments, ct);
        if (savedBatch.IsFailure)
            return savedBatch.Error;

        var storedFiles = savedBatch.Data!;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        var replyResult = ticket.AddStaffReply(command.StaffId, command.Body, storedFiles, utcNow);
        if (replyResult.IsFailure)
        {
            await attachmentStore.RollbackAsync(storedFiles, ct);
            return replyResult.Error;
        }

        var message = replyResult.Data!;

        try
        {
            await unitOfWork.TicketCommandRepository.AddMessageAsync(message, ct);
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
            {
                await attachmentStore.RollbackAsync(storedFiles, ct);
                return TicketErrors.UpdateFailed();
            }
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Persisting staff reply on ticket {TicketId} failed.", ticket.Id.Value);
            await attachmentStore.RollbackAsync(storedFiles, ct);
            return TicketErrors.UpdateFailed();
        }

        var dept = await unitOfWork.TicketDepartmentQueryRepository.GetByIdAsync(ticket.DepartmentId, ct);
        var topics = await unitOfWork.TicketTopicQueryRepository.GetByDepartmentAsync(ticket.DepartmentId, ct);
        var topicTitle = topics.FirstOrDefault(x => x.Id == ticket.TopicId.Value)?.Title ?? string.Empty;
        var deptName = dept?.Name ?? string.Empty;

        var attachmentDtos = message.Attachments
            .Select(a => new TicketAttachmentItemDto(a.Id.Value, a.FileName, a.ContentType, a.Size))
            .ToList();

        var staffName = string.IsNullOrWhiteSpace(command.StaffFullName)
            ? CustomerFacingSupportName
            : command.StaffFullName.Trim();

        var msgCreatedAt = message.CreatedAt == default ? utcNow : message.CreatedAt;
        var lastJalali = SupportDateText.JalaliDateTime(ticket.LastMessageAt);
        var msgJalali = SupportDateText.JalaliDateTime(msgCreatedAt);

        var customerMessage = new TicketMessageItemDto(
            message.Id.Value,
            (int)message.Type,
            IsStaff: true,
            CustomerFacingSupportName,
            message.Body,
            msgCreatedAt,
            attachmentDtos);

        var staffMessage = customerMessage with { AuthorDisplayName = staffName };

        var customerPush = new TicketThreadMessagePushDto(
            ticket.Id.Value,
            ticket.Number,
            (int)ticket.Status,
            (int)ticket.Priority,
            ticket.DepartmentId.Value,
            deptName,
            ticket.TopicId.Value,
            topicTitle,
            ticket.LastMessageAt,
            lastJalali,
            customerMessage,
            msgJalali);

        var staffPush = customerPush with { Message = staffMessage };

        await notifier.NotifyMessageAddedAsync(ticket.UserId, customerPush, staffPush, ct);

        return staffMessage;
    }
}

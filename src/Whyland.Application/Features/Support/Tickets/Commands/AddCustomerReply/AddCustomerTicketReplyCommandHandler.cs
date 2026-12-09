using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;

namespace Whyland.Application.Features.Support.Tickets.Commands.AddCustomerReply;

/// <summary>Handles <see cref="AddCustomerTicketReplyCommand"/>.</summary>
public sealed class AddCustomerTicketReplyCommandHandler(
    IUnitOfWork unitOfWork,
    TicketAttachmentBatchStore attachmentStore,
    ITicketNotifier notifier,
    TimeProvider timeProvider,
    IOptions<SupportOptions> options,
    ILogger<AddCustomerTicketReplyCommandHandler> logger)
    : ICommandHandler<AddCustomerTicketReplyCommand, TicketMessageItemDto>
{
    private readonly SupportOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<Result<TicketMessageItemDto>> Handle(
        AddCustomerTicketReplyCommand command,
        CancellationToken ct)
    {
        var ticket = await unitOfWork.TicketCommandRepository.GetByIdAsync(command.TicketId, ct);
        if (ticket is null || ticket.UserId != command.UserId)
            return TicketErrors.NotFound(command.TicketId);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var reopenWindow = TimeSpan.FromDays(Math.Max(0, _options.ReopenWindowDays));

        // Pre-check reopen eligibility before writing uploaded files to disk.
        if (ticket.IsClosed && !ticket.CanBeReopenedAt(utcNow, reopenWindow))
            return TicketErrors.ReopenWindowExpired(Math.Max(0, _options.ReopenWindowDays));

        var savedBatch = await attachmentStore.SaveBatchAsync(command.Attachments, ct);
        if (savedBatch.IsFailure)
            return savedBatch.Error;

        var storedFiles = savedBatch.Data!;
        var replyResult = ticket.AddCustomerReply(
            command.UserId,
            command.Body,
            storedFiles,
            utcNow,
            reopenWindow);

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
            logger.LogError(ex, "Persisting customer reply on ticket {TicketId} failed.", ticket.Id.Value);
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

        var authorName = string.IsNullOrWhiteSpace(command.CustomerFullName) ? "کاربر" : command.CustomerFullName.Trim();
        var msgCreatedAt = message.CreatedAt == default ? utcNow : message.CreatedAt;

        var messageDto = new TicketMessageItemDto(
            message.Id.Value,
            (int)message.Type,
            IsStaff: false,
            authorName,
            message.Body,
            msgCreatedAt,
            attachmentDtos);

        var push = new TicketThreadMessagePushDto(
            ticket.Id.Value,
            ticket.Number,
            (int)ticket.Status,
            (int)ticket.Priority,
            ticket.DepartmentId.Value,
            deptName,
            ticket.TopicId.Value,
            topicTitle,
            ticket.LastMessageAt,
            SupportDateText.JalaliDateTime(ticket.LastMessageAt),
            messageDto,
            SupportDateText.JalaliDateTime(msgCreatedAt));

        await notifier.NotifyMessageAddedAsync(ticket.UserId, push, push, ct);

        return messageDto;
    }
}

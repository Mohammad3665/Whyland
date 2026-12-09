using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;

namespace Whyland.Application.Features.Support.Tickets.Commands.CreateTicket;

/// <summary>Handles <see cref="CreateTicketCommand"/>.</summary>
public sealed class CreateTicketCommandHandler(
    IUnitOfWork unitOfWork,
    TicketAttachmentBatchStore attachmentStore,
    ITicketNotifier notifier,
    TimeProvider timeProvider,
    ILogger<CreateTicketCommandHandler> logger)
    : ICommandHandler<CreateTicketCommand, TicketId>
{
    /// <inheritdoc />
    public async Task<Result<TicketId>> Handle(CreateTicketCommand command, CancellationToken ct)
    {
        var department = await unitOfWork.TicketDepartmentCommandRepository.GetByIdAsync(command.DepartmentId, ct);
        if (department is null)
            return TicketDepartmentErrors.NotFound(command.DepartmentId);

        if (!department.IsActive)
            return TicketDepartmentErrors.Inactive();

        var topic = await unitOfWork.TicketTopicCommandRepository.GetByIdAsync(command.TopicId, ct);
        if (topic is null)
            return TicketTopicErrors.NotFound(command.TopicId);

        if (!topic.IsActive || topic.DepartmentId != department.Id)
            return TicketTopicErrors.InvalidForDepartment();

        var savedBatch = await attachmentStore.SaveBatchAsync(command.Attachments, ct);
        if (savedBatch.IsFailure)
            return savedBatch.Error;

        var storedFiles = savedBatch.Data!;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        var createdTicket = Ticket.Create(
            command.UserId,
            department.Id,
            topic.Id,
            topic.Priority,
            command.Subject,
            command.Body,
            storedFiles,
            utcNow);

        if (createdTicket.IsFailure)
        {
            await attachmentStore.RollbackAsync(storedFiles, ct);
            return createdTicket.Error;
        }

        var ticket = createdTicket.Data!;

        try
        {
            await unitOfWork.TicketCommandRepository.AddAsync(ticket, ct);
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
            {
                await attachmentStore.RollbackAsync(storedFiles, ct);
                return TicketErrors.CreateFailed();
            }
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Persisting new support ticket for user {UserId} failed.", command.UserId.Value);
            await attachmentStore.RollbackAsync(storedFiles, ct);
            return TicketErrors.CreateFailed();
        }

        await notifier.NotifyTicketCreatedAsync(
            ticket.Id,
            ticket.UserId,
            ticket.Number,
            ticket.Subject,
            department.Name,
            topic.Title,
            ticket.Priority,
            ct);

        return ticket.Id;
    }
}

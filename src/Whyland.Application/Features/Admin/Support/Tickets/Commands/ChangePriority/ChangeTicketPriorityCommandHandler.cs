using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="ChangeTicketPriorityCommand"/>.</summary>
public sealed class ChangeTicketPriorityCommandHandler(
    IUnitOfWork unitOfWork,
    ITicketNotifier notifier,
    ILogger<ChangeTicketPriorityCommandHandler> logger)
    : ICommandHandler<ChangeTicketPriorityCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ChangeTicketPriorityCommand command, CancellationToken ct)
    {
        var ticket = await unitOfWork.TicketCommandRepository.GetByIdAsync(command.TicketId, ct);
        if (ticket is null)
            return TicketErrors.NotFound(command.TicketId);

        var changed = ticket.ChangePriority(command.Priority);
        if (changed.IsFailure)
            return changed.Error;

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
                return TicketErrors.UpdateFailed();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Changing priority of ticket {TicketId} failed.", ticket.Id.Value);
            return TicketErrors.UpdateFailed();
        }

        await notifier.NotifyTicketStateChangedAsync(
            ticket.UserId,
            new TicketStateChangedPushDto(
                ticket.Id.Value,
                ticket.Number,
                (int)ticket.Status,
                (int)ticket.Priority,
                ticket.ClosedAt,
                CanCustomerReply: true),
            ct);

        return Result.Success();
    }
}

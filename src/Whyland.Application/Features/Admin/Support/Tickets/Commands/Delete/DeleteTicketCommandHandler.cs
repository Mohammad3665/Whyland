using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="DeleteTicketCommand"/>.</summary>
public sealed class DeleteTicketCommandHandler(
    IUnitOfWork unitOfWork,
    ITicketNotifier notifier,
    ILogger<DeleteTicketCommandHandler> logger)
    : ICommandHandler<DeleteTicketCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteTicketCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketCommandRepository;
        var ticket = await repository.GetByIdAsync(command.TicketId, ct);
        if (ticket is null)
            return TicketErrors.NotFound(command.TicketId);

        repository.SoftDelete(ticket);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
                return TicketErrors.SoftDeleteFailed();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Soft-deleting ticket {TicketId} failed.", ticket.Id.Value);
            return TicketErrors.SoftDeleteFailed();
        }

        await notifier.NotifyTicketStateChangedAsync(
            ticket.UserId,
            new TicketStateChangedPushDto(
                ticket.Id.Value,
                ticket.Number,
                (int)ticket.Status,
                (int)ticket.Priority,
                ticket.ClosedAt,
                CanCustomerReply: false),
            ct);

        return Result.Success();
    }
}

using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;

namespace Whyland.Application.Features.Support.Tickets.Commands.CloseMyTicket;

/// <summary>Handles <see cref="CloseCustomerTicketCommand"/>.</summary>
public sealed class CloseCustomerTicketCommandHandler(
    IUnitOfWork unitOfWork,
    ITicketNotifier notifier,
    TimeProvider timeProvider,
    IOptions<SupportOptions> options,
    ILogger<CloseCustomerTicketCommandHandler> logger)
    : ICommandHandler<CloseCustomerTicketCommand>
{
    private readonly SupportOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<Result> Handle(CloseCustomerTicketCommand command, CancellationToken ct)
    {
        var ticket = await unitOfWork.TicketCommandRepository.GetByIdAsync(command.TicketId, ct);
        if (ticket is null || ticket.UserId != command.UserId)
            return TicketErrors.NotFound(command.TicketId);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var closeResult = ticket.Close(command.UserId, utcNow);
        if (closeResult.IsFailure)
            return closeResult.Error;

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
                return TicketErrors.UpdateFailed();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Closing customer ticket {TicketId} failed.", ticket.Id.Value);
            return TicketErrors.UpdateFailed();
        }

        var canReply = _options.ReopenWindowDays > 0;
        await notifier.NotifyTicketStateChangedAsync(
            ticket.UserId,
            new TicketStateChangedPushDto(
                ticket.Id.Value,
                ticket.Number,
                (int)ticket.Status,
                (int)ticket.Priority,
                ticket.ClosedAt,
                canReply),
            ct);

        return Result.Success();
    }
}

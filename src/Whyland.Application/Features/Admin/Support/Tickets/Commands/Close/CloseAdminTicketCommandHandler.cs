using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="CloseAdminTicketCommand"/>.</summary>
public sealed class CloseAdminTicketCommandHandler(
    IUnitOfWork unitOfWork,
    ITicketNotifier notifier,
    TimeProvider timeProvider,
    IOptions<SupportOptions> options,
    ILogger<CloseAdminTicketCommandHandler> logger)
    : ICommandHandler<CloseAdminTicketCommand>
{
    private readonly SupportOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<Result> Handle(CloseAdminTicketCommand command, CancellationToken ct)
    {
        var ticket = await unitOfWork.TicketCommandRepository.GetByIdAsync(command.TicketId, ct);
        if (ticket is null)
            return TicketErrors.NotFound(command.TicketId);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var closed = ticket.Close(command.StaffId, utcNow);
        if (closed.IsFailure)
            return closed.Error;

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
                return TicketErrors.UpdateFailed();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Closing ticket {TicketId} by staff failed.", ticket.Id.Value);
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
                CanCustomerReply: _options.ReopenWindowDays > 0),
            ct);

        return Result.Success();
    }
}

using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Support;

namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Handles <see cref="RestoreTicketCommand"/>.</summary>
public sealed class RestoreTicketCommandHandler(
    IUnitOfWork unitOfWork,
    ITicketNotifier notifier,
    TimeProvider timeProvider,
    IOptions<SupportOptions> options,
    ILogger<RestoreTicketCommandHandler> logger)
    : ICommandHandler<RestoreTicketCommand>
{
    private readonly SupportOptions _options = options.Value;

    /// <inheritdoc />
    public async Task<Result> Handle(RestoreTicketCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketCommandRepository;
        var ticket = await repository.GetDeletedWithAttachmentsByIdAsync(command.Id, ct);
        if (ticket is null)
            return TicketErrors.NotFound(command.Id);

        repository.Restore(ticket);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
                return TicketErrors.RestoreFailed();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Restoring ticket {TicketId} failed.", ticket.Id.Value);
            return TicketErrors.RestoreFailed();
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var canReply = !ticket.IsClosed || ticket.CanBeReopenedAt(utcNow, TimeSpan.FromDays(Math.Max(0, _options.ReopenWindowDays)));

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

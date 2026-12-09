using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Handles <see cref="PurgeTicketCommand"/>.</summary>
public sealed class PurgeTicketCommandHandler(
    IUnitOfWork unitOfWork,
    ITicketAttachmentStorageService attachmentStorage,
    ILogger<PurgeTicketCommandHandler> logger)
    : ICommandHandler<PurgeTicketCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PurgeTicketCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketCommandRepository;
        var ticket = await repository.GetDeletedWithAttachmentsByIdAsync(command.Id, ct);
        if (ticket is null)
            return TicketErrors.NotFound(command.Id);

        var storagePaths = ticket.Messages
            .SelectMany(m => m.Attachments)
            .Select(a => a.StoragePath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        repository.Purge(ticket);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            if (saved.IsFailure)
                return TicketErrors.PurgeFailed();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Purging ticket {TicketId} failed.", ticket.Id.Value);
            return TicketErrors.PurgeFailed();
        }

        foreach (var path in storagePaths)
        {
            var deleted = await attachmentStorage.DeleteAsync(path, ct);
            if (deleted.IsFailure)
                logger.LogWarning("Attachment file {StoragePath} of purged ticket {TicketId} could not be deleted.", path, command.Id.Value);
        }

        return Result.Success();
    }
}

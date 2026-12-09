using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Handles <see cref="PurgeTicketTopicCommand"/>.</summary>
public sealed class PurgeTicketTopicCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<PurgeTicketTopicCommandHandler> logger)
    : ICommandHandler<PurgeTicketTopicCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PurgeTicketTopicCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketTopicCommandRepository;
        var topic = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (topic is null)
            return TicketTopicErrors.NotFound(command.Id);

        if (await repository.IsReferencedAsync(command.Id, ct))
            return TicketTopicErrors.InUse();

        repository.Purge(topic);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketTopicErrors.PurgeFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Purging support topic {TopicId} failed.", command.Id.Value);
            return TicketTopicErrors.PurgeFailed();
        }
    }
}

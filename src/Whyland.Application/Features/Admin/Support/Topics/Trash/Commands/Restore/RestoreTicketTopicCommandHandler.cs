using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Handles <see cref="RestoreTicketTopicCommand"/>.</summary>
public sealed class RestoreTicketTopicCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<RestoreTicketTopicCommandHandler> logger)
    : ICommandHandler<RestoreTicketTopicCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RestoreTicketTopicCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketTopicCommandRepository;
        var topic = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (topic is null)
            return TicketTopicErrors.NotFound(command.Id);

        if (await repository.ExistsByTitleAsync(topic.DepartmentId, topic.Title, command.Id, ct))
            return TicketTopicErrors.DuplicateTitle(topic.Title);

        repository.Restore(topic);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketTopicErrors.RestoreFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Restoring support topic {TopicId} failed.", command.Id.Value);
            return TicketTopicErrors.RestoreFailed();
        }
    }
}

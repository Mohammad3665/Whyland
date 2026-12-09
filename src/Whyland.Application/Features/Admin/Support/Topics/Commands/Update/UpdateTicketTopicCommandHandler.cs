using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Handles <see cref="UpdateTicketTopicCommand"/>.</summary>
public sealed class UpdateTicketTopicCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<UpdateTicketTopicCommandHandler> logger)
    : ICommandHandler<UpdateTicketTopicCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateTicketTopicCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketTopicCommandRepository;
        var topic = await repository.GetByIdAsync(command.Id, ct);
        if (topic is null)
            return TicketTopicErrors.NotFound(command.Id);

        var trimmedTitle = command.Title.Trim();
        if (await repository.ExistsByTitleAsync(topic.DepartmentId, trimmedTitle, command.Id, ct))
            return TicketTopicErrors.DuplicateTitle(trimmedTitle);

        var updated = topic.Update(command.Title, command.Priority, command.IsActive, command.DisplayOrder);
        if (updated.IsFailure)
            return updated.Error;

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketTopicErrors.UpdateFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Updating support topic {TopicId} failed.", command.Id.Value);
            return TicketTopicErrors.UpdateFailed();
        }
    }
}

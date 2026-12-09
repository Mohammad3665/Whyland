using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Handles <see cref="DeleteTicketTopicCommand"/>.</summary>
public sealed class DeleteTicketTopicCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<DeleteTicketTopicCommandHandler> logger)
    : ICommandHandler<DeleteTicketTopicCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteTicketTopicCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.TicketTopicCommandRepository;
        var topic = await repository.GetByIdAsync(command.Id, ct);
        if (topic is null)
            return TicketTopicErrors.NotFound(command.Id);

        if (await repository.HasOpenTicketsAsync(command.Id, ct))
            return TicketTopicErrors.HasOpenTickets();

        repository.SoftDelete(topic);

        try
        {
            var saved = await unitOfWork.SaveAsync(ct);
            return saved.IsFailure ? TicketTopicErrors.SoftDeleteFailed() : Result.Success();
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Soft-deleting support topic {TopicId} failed.", command.Id.Value);
            return TicketTopicErrors.SoftDeleteFailed();
        }
    }
}

namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Handles <see cref="ReorderTicketTopicsCommand"/> by renumbering DisplayOrder 1..n in the given visual order and persisting the change via the unit of work.</summary>
/// <param name="unitOfWork">The unit of work providing access to support topic persistence.</param>
public sealed class ReorderTicketTopicsCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<ReorderTicketTopicsCommand>
{
    /// <summary>Persists the new display order, or returns an error when persistence fails.</summary>
    /// <param name="command">The command carrying the department and the new ordering sequence.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(ReorderTicketTopicsCommand command, CancellationToken ct)
    {
        await unitOfWork.TicketTopicCommandRepository.ReorderAsync(command.DepartmentId, command.OrderedIds, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? TicketTopicErrors.ReorderFailed() : Result.Success();
    }
}

namespace Whyland.Application.Features.Admin.EpisodeAttachments.Commands.Delete;

/// <summary>
/// Handles <see cref="DeleteEpisodeAttachmentCommand"/> by soft-deleting the attachment metadata and
/// saving the change through the unit of work.
/// </summary>
/// <remarks>
/// The file stays in protected storage. A soft delete only hides the row, so the attachment can be
/// brought back and still find its file; removing the file belongs to a hard delete, which is the only
/// step after which no row points at it.
/// </remarks>
/// <param name="unitOfWork">The unit of work providing access to attachment persistence.</param>
public sealed class DeleteEpisodeAttachmentCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteEpisodeAttachmentCommand>
{
    /// <summary>
    /// Soft-deletes the requested attachment, or returns an error when it does not exist or
    /// persistence fails.
    /// </summary>
    /// <param name="command">The command containing the attachment identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(DeleteEpisodeAttachmentCommand command, CancellationToken ct)
    {
        var attachment = await unitOfWork.EpisodeAttachmentCommandRepository
            .GetByIdAsync(command.Id, ct);

        if (attachment is null)
            return EpisodeAttachmentErrors.NotFound(command.Id.Value);

        unitOfWork.EpisodeAttachmentCommandRepository.SoftDelete(attachment);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? EpisodeAttachmentErrors.DeleteFailed() : Result.Success();
    }
}

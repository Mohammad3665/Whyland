namespace Whyland.Application.Features.Admin.Episodes.Commands.Delete;

/// <summary>
/// Handles <see cref="DeleteEpisodeCommand"/> by soft-deleting an episode that no longer carries
/// attachments and compacting the section order. An episode with attachments is refused: deleting it
/// would orphan the files and their metadata (s7.8).
/// </summary>
/// <remarks>
/// The protected video file stays where it is. A soft delete only hides the row, so the episode can be
/// brought back with its video intact; the file is removed by a hard delete, which is the only step
/// after which no row points at it.
/// </remarks>
/// <param name="unitOfWork">The unit of work providing access to episode persistence.</param>
public sealed class DeleteEpisodeCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteEpisodeCommand>
{
    /// <summary>
    /// Soft-deletes the requested episode, or returns an error when it does not exist, still has
    /// attachments, or persistence fails.
    /// </summary>
    /// <param name="command">The command containing the episode identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(DeleteEpisodeCommand command, CancellationToken ct)
    {
        var episode = await unitOfWork.EpisodeCommandRepository.GetWithAttachmentsAsync(command.Id, ct);
        if (episode is null)
            return EpisodeErrors.NotFound(command.Id.Value);

        var sectionId = episode.SectionId;

        // The episode goes to the trash together with its attachments; the files themselves stay on
        // disk so a restore still finds them, and a permanent delete removes them.
        unitOfWork.EpisodeCommandRepository.SoftDeleteCascade(episode);

        // First save persists the soft delete so the compaction below does not include the hidden row.
        var saveResult = await unitOfWork.SaveAsync(ct);
        if (saveResult.IsFailure)
            return EpisodeErrors.SoftDeleteFailed();

        await unitOfWork.EpisodeCommandRepository.RenumberAsync(sectionId, ct);

        saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? EpisodeErrors.SoftDeleteFailed() : Result.Success();
    }
}

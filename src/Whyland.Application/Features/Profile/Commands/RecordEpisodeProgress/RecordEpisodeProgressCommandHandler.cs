namespace Whyland.Application.Features.Profile.Commands.RecordEpisodeProgress;

/// <summary>
/// Handles <see cref="RecordEpisodeProgressCommand"/> by touching the account's progress row of the
/// episode, creating it the first time (s4.7).
/// </summary>
/// <remarks>
/// Only an episode the caller may actually play is recorded: the buyer of the course, the staff
/// preview, or a free preview of the published course. A crafted call cannot pretend to have watched
/// anything else. The reported position is what lets the player resume after a closed tab or a
/// navigation away.
/// </remarks>
/// <param name="unitOfWork">The unit of work providing the ownership read and the tracked row.</param>
public sealed class RecordEpisodeProgressCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RecordEpisodeProgressCommand>
{
    /// <summary>Records the viewing, silently doing nothing for a course the account does not own.</summary>
    /// <param name="command">The account, the course, the episode and the reported position.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or the reason the progress was not stored.</returns>
    public async Task<Result> Handle(RecordEpisodeProgressCommand command, CancellationToken ct)
    {
        // The episode must belong to the course the URL names, and the caller must be allowed to watch
        // it: a buyer, staff preview, or a free preview. Anything else is silently ignored.
        var access = await unitOfWork.PublicCourseQueryRepository.GetEpisodeAccessAsync(command.EpisodeId, ct);

        if (access is null || access.CourseId != command.CourseId.Value)
            return Result.Success();

        if (!access.IsFree
            && !command.IsStaffPreview
            && !await unitOfWork.PublicCourseQueryRepository.IsEnrolledAsync(command.CourseId, command.UserId, ct))
        {
            return Result.Success();
        }

        var episodeId = EpisodeId.From(command.EpisodeId);
        var utcNow = DateTime.UtcNow;

        var position = command.PositionSeconds is > 0
            ? TimeSpan.FromSeconds(command.PositionSeconds.Value)
            : (TimeSpan?)null;

        var progress = await unitOfWork.UserEpisodeProgressCommandRepository.GetAsync(
            command.UserId, episodeId, ct);

        if (progress is null)
        {
            var started = UserEpisodeProgress.Start(command.UserId, episodeId, utcNow);
            started.Touch(position, utcNow);
            unitOfWork.UserEpisodeProgressCommandRepository.Add(started);
        }
        else
        {
            progress.Touch(position, utcNow);
        }

        return await unitOfWork.SaveAsync(ct);
    }
}

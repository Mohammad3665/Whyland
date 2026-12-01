using Microsoft.Extensions.Options;
using Whyland.Application.Common.Options;

namespace Whyland.Application.Features.Profile.Commands.RecordEpisodeProgress;

/// <summary>
/// Handles <see cref="RecordEpisodeProgressCommand"/> by touching the account's progress row of the
/// episode, creating it the first time, and by marking the episode watched once the reported position
/// passed the configured completion threshold (s4.7, s7.7.4.1).
/// </summary>
/// <remarks>
/// Only an episode the caller may actually play is recorded: the buyer of the course, the staff
/// preview, or a free preview of the published course. A crafted call cannot pretend to have watched
/// anything else. The reported position is capped to the episode's stored duration, so it never grows
/// past the video the way s7.7.4.4 forbids.
/// </remarks>
/// <param name="unitOfWork">The unit of work providing the ownership read and the tracked row.</param>
/// <param name="options">The configured share of a video that counts as a finished episode.</param>
public sealed class RecordEpisodeProgressCommandHandler(
    IUnitOfWork unitOfWork,
    IOptions<LearningOptions> options)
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

        // The stored position never runs past the video (s7.7.4.4). The player reports whole seconds,
        // so the duration is compared in the same unit.
        var reported = command.PositionSeconds is > 0 ? command.PositionSeconds.Value : 0;
        if (access.DurationSeconds > 0 && reported > access.DurationSeconds)
            reported = access.DurationSeconds;

        var position = reported > 0 ? TimeSpan.FromSeconds(reported) : (TimeSpan?)null;

        // Reaching the configured share of the video is what turns an episode into a finished one; a
        // shorter look only keeps it in progress (s7.7.4.1).
        var completed = access.DurationSeconds > 0
            && reported >= Math.Ceiling(access.DurationSeconds * options.Value.CompletionThreshold);

        var progress = await unitOfWork.UserEpisodeProgressCommandRepository.GetAsync(
            command.UserId, episodeId, ct);

        if (progress is null)
        {
            var started = UserEpisodeProgress.Start(command.UserId, episodeId, utcNow);

            if (completed)
                started.Complete(position, utcNow);
            else
                started.Touch(position, utcNow);

            unitOfWork.UserEpisodeProgressCommandRepository.Add(started);
        }
        else if (completed)
        {
            progress.Complete(position, utcNow);
        }
        else
        {
            progress.Touch(position, utcNow);
        }

        return await unitOfWork.SaveAsync(ct);
    }
}

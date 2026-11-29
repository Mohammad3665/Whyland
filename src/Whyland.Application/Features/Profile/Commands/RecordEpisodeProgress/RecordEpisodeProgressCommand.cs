namespace Whyland.Application.Features.Profile.Commands.RecordEpisodeProgress;

/// <summary>
/// Command that records that the signed-in buyer opened one episode of a purchased course, so the
/// «ادامه یادگیری» button of the course list resumes there (s4.7.3).
/// </summary>
/// <param name="UserId">The account watching; taken from the cookie, never from the form.</param>
/// <param name="CourseId">The course the episode belongs to.</param>
/// <param name="EpisodeId">The episode that was opened.</param>
/// <param name="PositionSeconds">
/// Where the player was when it reported, in whole seconds; null when only the visit is recorded.
/// </param>
/// <param name="IsStaffPreview">
/// Whether the caller holds the course-management permission, which also allows watching the episode.
/// </param>
public sealed record RecordEpisodeProgressCommand(
    UserId UserId,
    CourseId CourseId,
    long EpisodeId,
    int? PositionSeconds = null,
    bool IsStaffPreview = false) : ICommand;

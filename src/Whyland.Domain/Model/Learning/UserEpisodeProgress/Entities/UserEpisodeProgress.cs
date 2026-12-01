namespace Whyland.Domain.Model.Learning.UserEpisodeProgress.Entities;

/// <summary>
/// The per-user playback progress of a single episode, supporting resume and completion tracking (s4.7).
/// </summary>
public class UserEpisodeProgress
{
    #region Properties

    /// <summary>
    /// The user whose progress is tracked.
    /// </summary>
    public UserId UserId { get; private set; }

    /// <summary>
    /// The watched episode.
    /// </summary>
    public EpisodeId EpisodeId { get; private set; }

    /// <summary>
    /// Aggregate watch state of the episode for this user.
    /// </summary>
    public EpisodeWatchStatus Status { get; private set; }

    /// <summary>
    /// Last playback position used to resume the episode (s4.7.3).
    /// </summary>
    public TimeSpan? LastWatchedPosition { get; private set; }

    /// <summary>
    /// UTC time the user first started watching this episode.
    /// </summary>
    public DateTime? FirstWatchedAt { get; private set; }

    /// <summary>
    /// UTC time the user first fully watched the episode.
    /// </summary>
    public DateTime? CompletedAt { get; private set; }

    /// <summary>
    /// UTC time of the user's most recent watch activity.
    /// </summary>
    public DateTime? LastWatchedAt { get; private set; }

    /// <summary>
    /// UTC time the progress record was created.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// UTC time of the latest progress update.
    /// </summary>
    public DateTime? UpdatedAt { get; private set; }

    #endregion

    #region Construction

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// </summary>
    private UserEpisodeProgress() { }

    /// <summary>
    /// Opens the progress record of an episode this account has just started (s4.7).
    /// </summary>
    /// <param name="userId">The account watching.</param>
    /// <param name="episodeId">The episode being watched.</param>
    /// <param name="utcNow">The UTC time the episode was opened.</param>
    public static UserEpisodeProgress Start(UserId userId, EpisodeId episodeId, DateTime utcNow) =>
        new()
        {
            UserId = userId,
            EpisodeId = episodeId,
            Status = EpisodeWatchStatus.InProgress,
            FirstWatchedAt = utcNow,
            LastWatchedAt = utcNow,
            CreatedAt = utcNow,
        };

    #endregion

    #region Behaviour

    /// <summary>
    /// Records another viewing of the episode, optionally at a reported playback position. The most
    /// recently touched row of a course is the episode its «ادامه یادگیری» button resumes (s4.7.3).
    /// </summary>
    /// <param name="position">Last playback position, or null when the player reported none.</param>
    /// <param name="utcNow">The current UTC time.</param>
    public void Touch(TimeSpan? position, DateTime utcNow)
    {
        LastWatchedAt = utcNow;
        UpdatedAt = utcNow;

        if (position is { } point && point > TimeSpan.Zero)
            LastWatchedPosition = point;

        if (Status is EpisodeWatchStatus.NotWatched or EpisodeWatchStatus.Locked)
            Status = EpisodeWatchStatus.InProgress;
    }

    /// <summary>
    /// Marks the episode as watched once the viewer passed the completion threshold (s7.7.4.1). The
    /// first completion time is kept, so watching the episode again never rewrites when it was
    /// finished, and the status never falls back while playback continues.
    /// </summary>
    /// <param name="position">Last playback position, already capped to the episode's duration.</param>
    /// <param name="utcNow">The current UTC time.</param>
    public void Complete(TimeSpan? position, DateTime utcNow)
    {
        LastWatchedAt = utcNow;
        UpdatedAt = utcNow;
        Status = EpisodeWatchStatus.Watched;
        CompletedAt ??= utcNow;

        if (position is { } point && point > TimeSpan.Zero)
            LastWatchedPosition = point;
    }

    #endregion

    #region Relations

    /// <summary>
    /// The tracked user.
    /// </summary>
    public User User { get; private set; } = null!;

    /// <summary>
    /// The watched episode.
    /// </summary>
    public Episode Episode { get; private set; } = null!;

    #endregion
}

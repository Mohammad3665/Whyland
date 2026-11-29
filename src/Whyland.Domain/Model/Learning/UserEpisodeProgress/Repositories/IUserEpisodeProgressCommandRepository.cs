using UserEpisodeProgressEntity = Whyland.Domain.Model.Learning.UserEpisodeProgress.Entities.UserEpisodeProgress;

namespace Whyland.Domain.Model.Learning.UserEpisodeProgress.Repositories;

/// <summary>
/// Command-side repository for the per-user playback progress of an episode (s4.7).
/// Implemented with EF Core (change tracking); persistence goes through
/// <c>IUnitOfWork.SaveAsync()</c> — this interface never saves on its own.
/// </summary>
public interface IUserEpisodeProgressCommandRepository
{
    /// <summary>Returns the tracked progress row, or null when the account never opened the episode.</summary>
    /// <param name="userId">The account whose progress is read.</param>
    /// <param name="episodeId">The watched episode.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked progress row, or null.</returns>
    Task<UserEpisodeProgressEntity?> GetAsync(UserId userId, EpisodeId episodeId, CancellationToken ct = default);

    /// <summary>Adds a progress row; persisted on SaveAsync.</summary>
    /// <param name="progress">The new row to track.</param>
    void Add(UserEpisodeProgressEntity progress);
}

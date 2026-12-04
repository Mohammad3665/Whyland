using Whyland.Domain.Model.Learning.UserEpisodeProgress.Repositories;

using UserEpisodeProgressEntity = Whyland.Domain.Model.Learning.UserEpisodeProgress.Entities.UserEpisodeProgress;

namespace Whyland.Infrastructure.Persistence.Repositories.Learning.UserEpisodeProgress;

/// <summary>EF Core command repository for the per-user playback progress of an episode, on the shared scoped <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.</summary>
/// <param name="context">The scoped context holding the tracked progress row.</param>
public sealed class UserEpisodeProgressCommandRepository(WhylandDbContext context)
    : IUserEpisodeProgressCommandRepository
{
    /// <inheritdoc/>
    public Task<UserEpisodeProgressEntity?> GetAsync(
        UserId userId,
        EpisodeId episodeId,
        CancellationToken ct = default)
        => context.UserEpisodeProgresses.FirstOrDefaultAsync(
            x => x.UserId == userId && x.EpisodeId == episodeId, ct);

    /// <inheritdoc/>
    public void Add(UserEpisodeProgressEntity progress) => context.UserEpisodeProgresses.Add(progress);
}

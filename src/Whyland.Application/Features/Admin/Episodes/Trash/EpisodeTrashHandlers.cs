using Microsoft.EntityFrameworkCore;

using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Domain.Model.Catalog.Episode.Errors;
using Whyland.Shared.Dtos.Catalog.Episode;

namespace Whyland.Application.Features.Admin.Episodes.Trash;

/// <summary>Returns the soft-deleted episodes of one section.</summary>
/// <param name="SectionId">The section whose trashed episodes are read.</param>
public sealed record GetDeletedEpisodesQuery(CourseSectionId SectionId)
    : IQuery<IReadOnlyList<EpisodeTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedEpisodesQuery"/>.</summary>
public sealed class GetDeletedEpisodesQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedEpisodesQueryHandler> logger)
    : IQueryHandler<GetDeletedEpisodesQuery, IReadOnlyList<EpisodeTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedEpisodesQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<EpisodeTrashItemDto>>> Handle(
        GetDeletedEpisodesQuery query, CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.EpisodeQueryRepository.GetDeletedAsync(query.SectionId, ct);
            return Result<IReadOnlyList<EpisodeTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the episode trash of section {SectionId} failed.", query.SectionId.Value);
            return Result<IReadOnlyList<EpisodeTrashItemDto>>.Failure(EpisodeErrors.ListFailed());
        }
    }
}

/// <summary>Brings a trashed episode back to its section.</summary>
/// <param name="Id">The episode to restore.</param>
public sealed record RestoreEpisodeCommand(EpisodeId Id) : ICommand;

/// <summary>Restores an episode only when its section is live again.</summary>
public sealed class RestoreEpisodeCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreEpisodeCommand>
{
    /// <summary>Handles <see cref="RestoreEpisodeCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreEpisodeCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.EpisodeCommandRepository;

        var episode = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (episode is null)
            return EpisodeErrors.NotFound(command.Id.Value);

        var section = await unitOfWork.CourseSectionCommandRepository.GetByIdAsync(episode.SectionId, ct);
        if (section is null)
            return EpisodeErrors.SectionNotRestored();

        try
        {
            repository.Restore(episode);

            // First save clears the stamp so the compaction counts the row as live again.
            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(episode.SectionId, ct);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return EpisodeErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed episode and its attachments.</summary>
/// <param name="Id">The episode to purge.</param>
public sealed record PurgeEpisodeCommand(EpisodeId Id) : ICommand;

/// <summary>Removes the episode row and the files below it for good.</summary>
public sealed class PurgeEpisodeCommandHandler(
    IUnitOfWork unitOfWork,
    IVideoStorageService videoStorage,
    IAttachmentStorageService attachmentStorage)
    : ICommandHandler<PurgeEpisodeCommand>
{
    /// <summary>Handles <see cref="PurgeEpisodeCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeEpisodeCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.EpisodeCommandRepository;

        var episode = await repository.GetForPurgeAsync(command.Id, ct);
        if (episode is null || !episode.IsDeleted)
            return EpisodeErrors.NotFound(command.Id.Value);

        var video = episode.Video is { Length: > 0 } value && !Domain.Model.Catalog.Episode.Entities.Episode.IsExternalVideo(value)
            ? value
            : null;

        var attachments = episode.Attachments.Select(a => a.StoragePath).ToList();

        repository.Purge(episode);

        try
        {
            await unitOfWork.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            return EpisodeErrors.PurgeFailed();
        }

        if (video is not null)
            await videoStorage.DeleteAsync(video, ct);

        foreach (var attachment in attachments)
            await attachmentStorage.DeleteAsync(attachment, ct);

        return Result.Success();
    }
}

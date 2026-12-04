using Microsoft.EntityFrameworkCore;

using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Domain.Model.Catalog.EpisodeAttachment.Errors;
using Whyland.Shared.Dtos.Catalog.Episode;

namespace Whyland.Application.Features.Admin.EpisodeAttachments.Trash;

/// <summary>Returns the soft-deleted attachments of one episode.</summary>
/// <param name="EpisodeId">The episode whose trashed attachments are read.</param>
public sealed record GetDeletedEpisodeAttachmentsQuery(EpisodeId EpisodeId)
    : IQuery<IReadOnlyList<EpisodeAttachmentTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedEpisodeAttachmentsQuery"/>.</summary>
public sealed class GetDeletedEpisodeAttachmentsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedEpisodeAttachmentsQueryHandler> logger)
    : IQueryHandler<GetDeletedEpisodeAttachmentsQuery, IReadOnlyList<EpisodeAttachmentTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedEpisodeAttachmentsQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<EpisodeAttachmentTrashItemDto>>> Handle(
        GetDeletedEpisodeAttachmentsQuery query, CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.EpisodeAttachmentQueryRepository.GetDeletedAsync(query.EpisodeId, ct);
            return Result<IReadOnlyList<EpisodeAttachmentTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the attachment trash of episode {EpisodeId} failed.", query.EpisodeId.Value);
            return Result<IReadOnlyList<EpisodeAttachmentTrashItemDto>>.Failure(
                EpisodeAttachmentErrors.ListFailed());
        }
    }
}

/// <summary>Brings a trashed attachment back to its episode.</summary>
/// <param name="Id">The attachment to restore.</param>
public sealed record RestoreEpisodeAttachmentCommand(EpisodeAttachmentId Id) : ICommand;

/// <summary>Restores an attachment only when its episode is live again.</summary>
public sealed class RestoreEpisodeAttachmentCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreEpisodeAttachmentCommand>
{
    /// <summary>Handles <see cref="RestoreEpisodeAttachmentCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreEpisodeAttachmentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.EpisodeAttachmentCommandRepository;

        var attachment = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (attachment is null)
            return EpisodeAttachmentErrors.NotFound(command.Id.Value);

        var episode = await unitOfWork.EpisodeCommandRepository.GetByIdAsync(attachment.EpisodeId, ct);
        if (episode is null)
            return EpisodeAttachmentErrors.EpisodeNotRestored();

        try
        {
            repository.Restore(attachment);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return EpisodeAttachmentErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed attachment and its stored file.</summary>
/// <param name="Id">The attachment to purge.</param>
public sealed record PurgeEpisodeAttachmentCommand(EpisodeAttachmentId Id) : ICommand;

/// <summary>Removes the attachment row, then the protected file it pointed at.</summary>
public sealed class PurgeEpisodeAttachmentCommandHandler(
    IUnitOfWork unitOfWork,
    IAttachmentStorageService attachmentStorage)
    : ICommandHandler<PurgeEpisodeAttachmentCommand>
{
    /// <summary>Handles <see cref="PurgeEpisodeAttachmentCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeEpisodeAttachmentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.EpisodeAttachmentCommandRepository;

        var attachment = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (attachment is null)
            return EpisodeAttachmentErrors.NotFound(command.Id.Value);

        repository.Purge(attachment);

        try
        {
            await unitOfWork.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            return EpisodeAttachmentErrors.PurgeFailed();
        }

        await attachmentStorage.DeleteAsync(attachment.StoragePath, ct);
        return Result.Success();
    }
}

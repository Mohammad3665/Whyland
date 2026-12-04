using Microsoft.EntityFrameworkCore;

using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Domain.Model.Catalog.CourseSection.Errors;
using Whyland.Shared.Dtos.Catalog.CourseSection;

using EpisodeEntity = Whyland.Domain.Model.Catalog.Episode.Entities.Episode;

namespace Whyland.Application.Features.Admin.CourseSections.Trash;

/// <summary>Returns the soft-deleted sections of one course.</summary>
/// <param name="CourseId">The course whose trashed sections are read.</param>
public sealed record GetDeletedCourseSectionsQuery(CourseId CourseId)
    : IQuery<IReadOnlyList<CourseSectionTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedCourseSectionsQuery"/>.</summary>
public sealed class GetDeletedCourseSectionsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedCourseSectionsQueryHandler> logger)
    : IQueryHandler<GetDeletedCourseSectionsQuery, IReadOnlyList<CourseSectionTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedCourseSectionsQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<CourseSectionTrashItemDto>>> Handle(
        GetDeletedCourseSectionsQuery query, CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.CourseSectionQueryRepository.GetDeletedAsync(query.CourseId, ct);
            return Result<IReadOnlyList<CourseSectionTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the section trash of course {CourseId} failed.", query.CourseId.Value);
            return Result<IReadOnlyList<CourseSectionTrashItemDto>>.Failure(CourseSectionErrors.ListFailed());
        }
    }
}

/// <summary>Brings a trashed section back to its course.</summary>
/// <param name="Id">The section to restore.</param>
public sealed record RestoreCourseSectionCommand(CourseSectionId Id) : ICommand;

/// <summary>Restores a section only when its course is live again.</summary>
public sealed class RestoreCourseSectionCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreCourseSectionCommand>
{
    /// <summary>Handles <see cref="RestoreCourseSectionCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreCourseSectionCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CourseSectionCommandRepository;

        var section = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (section is null)
            return CourseSectionErrors.NotFound(command.Id);

        // A live section under a hidden course would be unreachable from the curriculum page.
        var course = await unitOfWork.CourseCommandRepository.GetByIdAsync(section.CourseId, ct);
        if (course is null)
            return CourseSectionErrors.CourseNotRestored();

        try
        {
            repository.Restore(section);

            // First save clears the stamp so the compaction counts the row as live again.
            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(section.CourseId, ct);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CourseSectionErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed section and its episodes.</summary>
/// <param name="Id">The section to purge.</param>
public sealed record PurgeCourseSectionCommand(CourseSectionId Id) : ICommand;

/// <summary>Removes the section row and the files below it for good.</summary>
public sealed class PurgeCourseSectionCommandHandler(
    IUnitOfWork unitOfWork,
    IVideoStorageService videoStorage,
    IAttachmentStorageService attachmentStorage)
    : ICommandHandler<PurgeCourseSectionCommand>
{
    /// <summary>Handles <see cref="PurgeCourseSectionCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeCourseSectionCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CourseSectionCommandRepository;

        var section = await repository.GetForPurgeAsync(command.Id, ct);
        if (section is null || !section.IsDeleted)
            return CourseSectionErrors.NotFound(command.Id);

        var videos = section.Episodes
            .Select(e => e.Video)
            .Where(v => !string.IsNullOrWhiteSpace(v) && !EpisodeEntity.IsExternalVideo(v))
            .Select(v => v!)
            .ToList();

        var attachments = section.Episodes.SelectMany(e => e.Attachments)
            .Select(a => a.StoragePath)
            .ToList();

        repository.Purge(section);

        try
        {
            await unitOfWork.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            return CourseSectionErrors.PurgeFailed();
        }

        foreach (var video in videos)
            await videoStorage.DeleteAsync(video, ct);

        foreach (var attachment in attachments)
            await attachmentStorage.DeleteAsync(attachment, ct);

        return Result.Success();
    }
}

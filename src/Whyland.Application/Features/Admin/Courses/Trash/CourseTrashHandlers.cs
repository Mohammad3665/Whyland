using Microsoft.EntityFrameworkCore;

using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Application.Features.Admin.EditorImages;
using Whyland.Domain.Model.Catalog.Course.Errors;
using Whyland.Shared.Dtos.Catalog.Course;

using EpisodeEntity = Whyland.Domain.Model.Catalog.Episode.Entities.Episode;

namespace Whyland.Application.Features.Admin.Courses.Trash;

/// <summary>Returns the soft-deleted courses of the trash page.</summary>
public sealed record GetDeletedCoursesQuery : IQuery<IReadOnlyList<CourseTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedCoursesQuery"/> through the Dapper query repository.</summary>
public sealed class GetDeletedCoursesQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedCoursesQueryHandler> logger)
    : IQueryHandler<GetDeletedCoursesQuery, IReadOnlyList<CourseTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedCoursesQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<CourseTrashItemDto>>> Handle(
        GetDeletedCoursesQuery query, CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.CourseQueryRepository.GetDeletedAsync(ct);
            return Result<IReadOnlyList<CourseTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the course trash failed.");
            return Result<IReadOnlyList<CourseTrashItemDto>>.Failure(CourseErrors.ListFailed());
        }
    }
}

/// <summary>Brings a trashed course back to the live list.</summary>
/// <param name="Id">The course to restore.</param>
public sealed record RestoreCourseCommand(CourseId Id) : ICommand;

/// <summary>Restores a course when its slug is still free.</summary>
public sealed class RestoreCourseCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreCourseCommand>
{
    /// <summary>Handles <see cref="RestoreCourseCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreCourseCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CourseCommandRepository;

        var course = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (course is null)
            return CourseErrors.NotFound(command.Id);

        // The unique slug index only covers live rows, so a course created while this one sat in the
        // trash may hold the slug now. Restoring would silently break the URL contract.
        if (await repository.IsSlugTakenAsync(course.Slug, command.Id, ct))
            return CourseErrors.RestoreSlugTaken(course.Slug);

        try
        {
            repository.Restore(course);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CourseErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed course and everything under it.</summary>
/// <param name="Id">The course to purge.</param>
public sealed record PurgeCourseCommand(CourseId Id) : ICommand;

/// <summary>Removes the course row for good. Its sections, episodes, attachments and FAQs go with it through the database cascade; the files those rows pointed at are removed best-effort afterwards.</summary>
public sealed class PurgeCourseCommandHandler(
    IUnitOfWork unitOfWork,
    IImageStorageService imageStorage,
    IVideoStorageService videoStorage,
    IAttachmentStorageService attachmentStorage)
    : ICommandHandler<PurgeCourseCommand>
{
    /// <summary>Handles <see cref="PurgeCourseCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeCourseCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CourseCommandRepository;

        var course = await repository.GetForPurgeAsync(command.Id, ct);
        if (course is null || !course.IsDeleted)
            return CourseErrors.NotFound(command.Id);

        var image = course.MainImage;
        var description = course.Description;
        var videos = course.Sections
            .SelectMany(s => s.Episodes)
            .Select(e => e.Video)
            .Where(v => !string.IsNullOrWhiteSpace(v) && !EpisodeEntity.IsExternalVideo(v))
            .Select(v => v!)
            .ToList();

        var attachments = course.Sections
            .SelectMany(s => s.Episodes)
            .SelectMany(e => e.Attachments)
            .Select(a => a.StoragePath)
            .ToList();

        repository.Purge(course);

        try
        {
            await unitOfWork.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            return CourseErrors.PurgeFailed();
        }

        if (!string.IsNullOrWhiteSpace(image))
            await CourseImageStore.DeleteAsync(imageStorage, image, ct);

        // The description went with the row, so the pictures it embedded are unreachable too.
        await RichTextImageStore.DeleteAllAsync(imageStorage, description, ct);

        foreach (var video in videos)
            await videoStorage.DeleteAsync(video, ct);

        foreach (var attachment in attachments)
            await attachmentStorage.DeleteAsync(attachment, ct);

        return Result.Success();
    }
}

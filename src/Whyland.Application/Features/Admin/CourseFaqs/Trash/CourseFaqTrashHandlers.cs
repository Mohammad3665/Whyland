using Microsoft.EntityFrameworkCore;

using Whyland.Domain.Model.Catalog.CourseFaq.Errors;
using Whyland.Shared.Dtos.Catalog.CourseFaq;

namespace Whyland.Application.Features.Admin.CourseFaqs.Trash;

/// <summary>Returns the soft-deleted questions of one course.</summary>
/// <param name="CourseId">The course whose trashed questions are read.</param>
public sealed record GetDeletedCourseFaqsQuery(CourseId CourseId)
    : IQuery<IReadOnlyList<CourseFaqTrashItemDto>>;

/// <summary>Handles <see cref="GetDeletedCourseFaqsQuery"/>.</summary>
public sealed class GetDeletedCourseFaqsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedCourseFaqsQueryHandler> logger)
    : IQueryHandler<GetDeletedCourseFaqsQuery, IReadOnlyList<CourseFaqTrashItemDto>>
{
    /// <summary>Handles <see cref="GetDeletedCourseFaqsQuery"/>.</summary>
    /// <param name="query">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public async Task<Result<IReadOnlyList<CourseFaqTrashItemDto>>> Handle(
        GetDeletedCourseFaqsQuery query, CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.CourseFaqQueryRepository.GetDeletedAsync(query.CourseId, ct);
            return Result<IReadOnlyList<CourseFaqTrashItemDto>>.Success(rows);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex, "Reading the course FAQ trash of course {CourseId} failed.", query.CourseId.Value);
            return Result<IReadOnlyList<CourseFaqTrashItemDto>>.Failure(CourseFaqErrors.ListFailed());
        }
    }
}

/// <summary>Brings a trashed course question back to its course.</summary>
/// <param name="Id">The question to restore.</param>
public sealed record RestoreCourseFaqCommand(CourseFaqId Id) : ICommand;

/// <summary>Restores a course question only when its course is live again.</summary>
public sealed class RestoreCourseFaqCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreCourseFaqCommand>
{
    /// <summary>Handles <see cref="RestoreCourseFaqCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreCourseFaqCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CourseFaqCommandRepository;

        var faq = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (faq is null)
            return CourseFaqErrors.NotFound(command.Id);

        var course = await unitOfWork.CourseCommandRepository.GetByIdAsync(faq.CourseId, ct);
        if (course is null)
            return CourseFaqErrors.CourseNotRestored();

        try
        {
            repository.Restore(faq);

            // First save clears the stamp so the compaction counts the row as live again.
            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(faq.CourseId, ct);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CourseFaqErrors.RestoreFailed();
        }
    }
}

/// <summary>Permanently deletes a trashed course question.</summary>
/// <param name="Id">The question to purge.</param>
public sealed record PurgeCourseFaqCommand(CourseFaqId Id) : ICommand;

/// <summary>Removes the question row for good.</summary>
public sealed class PurgeCourseFaqCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<PurgeCourseFaqCommand>
{
    /// <summary>Handles <see cref="PurgeCourseFaqCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeCourseFaqCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CourseFaqCommandRepository;

        var faq = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (faq is null)
            return CourseFaqErrors.NotFound(command.Id);

        repository.Purge(faq);

        try
        {
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CourseFaqErrors.PurgeFailed();
        }
    }
}

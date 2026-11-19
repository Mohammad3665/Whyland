using Whyland.Domain.Model.Catalog.Course.Errors;

namespace Whyland.Application.Features.Admin.Courses.Commands.Delete;

/// <summary>
/// Handles <see cref="DeleteCourseCommand"/> by soft-deleting the course through the command
/// repository and saving the change via the unit of work.
/// </summary>
/// <remarks>
/// The cover image stays on disk. A soft delete only hides the row, so the course can be brought back
/// and still find its image; the file is removed by a hard delete, which is the only step after which
/// no row points at it.
/// </remarks>
/// <param name="unitOfWork">The unit of work providing access to course persistence.</param>
public sealed class DeleteCourseCommandHandler(IUnitOfWork unitOfWork) : ICommandHandler<DeleteCourseCommand>
{
    /// <summary>
    /// Soft-deletes the requested course, or returns an error when it does not exist or persistence
    /// fails.
    /// </summary>
    /// <param name="command">The command containing the course identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(DeleteCourseCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CourseCommandRepository;

        var course = await repository.GetWithCurriculumAsync(command.Id, ct);
        if (course is null)
            return CourseErrors.NotFound(command.Id);

        // The course is deleted together with its FAQs, sections, episodes and attachments. A soft
        // delete only stamps the rows, so every file stays where it is until a permanent delete.
        repository.SoftDeleteCascade(course);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? CourseErrors.SoftDeleteFailed() : Result.Success();
    }
}

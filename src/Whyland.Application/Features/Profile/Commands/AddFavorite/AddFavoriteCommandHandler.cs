using Whyland.Domain.Model.Catalog.Course.Errors;
using Whyland.Domain.Model.Interactions.FavoriteCourse.Entities;

namespace Whyland.Application.Features.Profile.Commands.AddFavorite;

/// <summary>
/// Handles <see cref="AddFavoriteCommand"/> by checking that the course is public and that the link
/// does not exist yet, then persisting the new link through the unit of work.
/// </summary>
/// <param name="unitOfWork">The unit of work providing the catalog read and the tracked link.</param>
public sealed class AddFavoriteCommandHandler(IUnitOfWork unitOfWork) : ICommandHandler<AddFavoriteCommand>
{
    /// <summary>
    /// Adds the link. A course that is missing, deleted or not published is reported as not found, so
    /// the button cannot be used to probe hidden rows.
    /// </summary>
    /// <param name="command">The account and the course to save.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(AddFavoriteCommand command, CancellationToken ct)
    {
        if (!await unitOfWork.PublicCourseQueryRepository.ExistsPublishedAsync(command.CourseId, ct))
            return CourseErrors.NotFound(command.CourseId);

        var existing = await unitOfWork.FavoriteCourseCommandRepository.GetAsync(
            command.UserId, command.CourseId, ct);

        if (existing is not null)
            return CourseErrors.AlreadyInWishlist(command.CourseId);

        unitOfWork.FavoriteCourseCommandRepository.Add(
            FavoriteCourse.Create(command.UserId, command.CourseId));

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? CourseErrors.FavoriteAddFailed() : Result.Success();
    }
}

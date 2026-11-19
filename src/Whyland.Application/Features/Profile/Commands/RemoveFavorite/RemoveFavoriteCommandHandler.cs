using Whyland.Domain.Model.Catalog.Course.Errors;

namespace Whyland.Application.Features.Profile.Commands.RemoveFavorite;

/// <summary>
/// Handles <see cref="RemoveFavoriteCommand"/> by removing the wishlist link of the account and the
/// course, and persisting that through the unit of work.
/// </summary>
/// <param name="unitOfWork">The unit of work providing the tracked favorite link.</param>
public sealed class RemoveFavoriteCommandHandler(IUnitOfWork unitOfWork) : ICommandHandler<RemoveFavoriteCommand>
{
    /// <summary>
    /// Removes the link, or returns a not-found failure when the account does not have it — the same
    /// answer for a course that does not exist and one that belongs to somebody else's wishlist.
    /// </summary>
    /// <param name="command">The account and the course to remove.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(RemoveFavoriteCommand command, CancellationToken ct)
    {
        var favorite = await unitOfWork.FavoriteCourseCommandRepository.GetAsync(
            command.UserId, command.CourseId, ct);

        if (favorite is null)
            return CourseErrors.NotInWishlist(command.CourseId);

        unitOfWork.FavoriteCourseCommandRepository.Remove(favorite);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? CourseErrors.FavoriteRemoveFailed() : Result.Success();
    }
}

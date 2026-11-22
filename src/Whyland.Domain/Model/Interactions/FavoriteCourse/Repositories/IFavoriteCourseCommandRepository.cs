using FavoriteCourseEntity = Whyland.Domain.Model.Interactions.FavoriteCourse.Entities.FavoriteCourse;

namespace Whyland.Domain.Model.Interactions.FavoriteCourse.Repositories;

/// <summary>
/// Command-side repository for the favorite (wishlist) link.
/// Implemented with EF Core (change tracking); persistence goes through
/// <c>IUnitOfWork.SaveAsync()</c> — this interface never saves on its own.
/// </summary>
public interface IFavoriteCourseCommandRepository
{
    /// <summary>Returns the tracked link, or null when the account never favorited that course.</summary>
    /// <param name="userId">The account that owns the link.</param>
    /// <param name="courseId">The favorited course.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked link, or null.</returns>
    Task<FavoriteCourseEntity?> GetAsync(UserId userId, CourseId courseId, CancellationToken ct = default);

    /// <summary>Adds the link; persisted on SaveAsync.</summary>
    /// <param name="favorite">The new link to track.</param>
    void Add(FavoriteCourseEntity favorite);

    /// <summary>Removes the link; persisted on SaveAsync.</summary>
    /// <param name="favorite">The tracked link to remove.</param>
    void Remove(FavoriteCourseEntity favorite);
}

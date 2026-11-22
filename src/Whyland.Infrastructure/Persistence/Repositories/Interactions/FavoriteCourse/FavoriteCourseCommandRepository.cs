using Whyland.Domain.Model.Interactions.FavoriteCourse.Repositories;

using FavoriteCourseEntity = Whyland.Domain.Model.Interactions.FavoriteCourse.Entities.FavoriteCourse;

namespace Whyland.Infrastructure.Persistence.Repositories.Interactions.FavoriteCourse;

/// <summary>
/// EF Core command repository for the favorite (wishlist) link, on the shared scoped
/// <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.
/// </summary>
/// <param name="context">The scoped context holding the tracked link.</param>
public sealed class FavoriteCourseCommandRepository(WhylandDbContext context) : IFavoriteCourseCommandRepository
{
    public Task<FavoriteCourseEntity?> GetAsync(
        UserId userId,
        CourseId courseId,
        CancellationToken ct = default)
        => context.FavoriteCourses.FirstOrDefaultAsync(
            x => x.UserId == userId && x.CourseId == courseId, ct);

    public void Add(FavoriteCourseEntity favorite) => context.FavoriteCourses.Add(favorite);

    public void Remove(FavoriteCourseEntity favorite) => context.FavoriteCourses.Remove(favorite);
}

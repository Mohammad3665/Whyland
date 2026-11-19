namespace Whyland.Application.Features.Profile.Queries.GetFavorites;

/// <summary>
/// Query that returns the courses the signed-in account marked as a favorite, for the «دوره‌های مورد
/// علاقه» page.
/// </summary>
/// <param name="UserId">The account whose favorites are read.</param>
public sealed record GetProfileFavoritesQuery(UserId UserId) : IQuery<IReadOnlyList<ProfileFavoriteItemDto>>;

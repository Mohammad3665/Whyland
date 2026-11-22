using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Profile.Queries.GetFavorites;

/// <summary>
/// Query that returns one page of the courses the signed-in account marked as a favorite, for the
/// «دوره‌های مورد علاقه» page.
/// </summary>
/// <param name="UserId">The account whose favorites are read.</param>
/// <param name="Page">The one-based page to read; the lists are paged on the server.</param>
public sealed record GetProfileFavoritesQuery(UserId UserId, int Page = 1)
    : IQuery<PagedResult<ProfileFavoriteItemDto>>;

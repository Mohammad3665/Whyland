using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Profile.Queries.GetFavorites;

/// <summary>
/// Handles <see cref="GetProfileFavoritesQuery"/> by reading one page of the account's favorite links
/// through the profile query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfileFavoritesQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfileFavoritesQuery, PagedResult<ProfileFavoriteItemDto>>
{
    /// <summary>Returns the requested page of favorited courses, newest first.</summary>
    /// <param name="query">The query naming the account and the page.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The page of favorited courses and how many there are in total.</returns>
    public async Task<Result<PagedResult<ProfileFavoriteItemDto>>> Handle(
        GetProfileFavoritesQuery query,
        CancellationToken ct)
    {
        var page = ProfileListPaging.NormalizePage(query.Page);

        var favorites = await unitOfWork.ProfileQueryRepository.GetFavoritesAsync(
            query.UserId, page, ProfileListPaging.PageSize, ct);

        // A page past the end reads nothing; answering with the last real page keeps the list visible
        // instead of showing the empty state for an account that has favorites.
        if (favorites.Items.Count == 0 && favorites.TotalCount > 0 && favorites.Page > 1)
            favorites = await unitOfWork.ProfileQueryRepository.GetFavoritesAsync(
                query.UserId, favorites.TotalPages, ProfileListPaging.PageSize, ct);

        return Result<PagedResult<ProfileFavoriteItemDto>>.Success(favorites);
    }
}

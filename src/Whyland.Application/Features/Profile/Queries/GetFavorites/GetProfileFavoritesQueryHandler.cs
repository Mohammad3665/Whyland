namespace Whyland.Application.Features.Profile.Queries.GetFavorites;

/// <summary>
/// Handles <see cref="GetProfileFavoritesQuery"/> by reading the account's favorite links through the
/// profile query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfileFavoritesQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfileFavoritesQuery, IReadOnlyList<ProfileFavoriteItemDto>>
{
    /// <summary>Returns the favorited courses, newest first.</summary>
    /// <param name="query">The query naming the account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The list of favorited courses.</returns>
    public async Task<Result<IReadOnlyList<ProfileFavoriteItemDto>>> Handle(
        GetProfileFavoritesQuery query,
        CancellationToken ct)
    {
        var favorites = await unitOfWork.ProfileQueryRepository.GetFavoritesAsync(query.UserId, ct);
        return Result<IReadOnlyList<ProfileFavoriteItemDto>>.Success(favorites);
    }
}

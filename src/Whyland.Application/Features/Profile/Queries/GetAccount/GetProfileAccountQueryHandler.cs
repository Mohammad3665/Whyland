using Whyland.Shared.Dtos.Identity.Profile;

namespace Whyland.Application.Features.Profile.Queries.GetAccount;

/// <summary>
/// Handles <see cref="GetProfileAccountQuery"/> by reading the one account row through the profile
/// query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfileAccountQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfileAccountQuery, ProfileAccountDto>
{
    /// <summary>Returns the account row, or a not-found failure when it is gone.</summary>
    /// <param name="query">The query naming the account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The account row, or an error.</returns>
    public async Task<Result<ProfileAccountDto>> Handle(GetProfileAccountQuery query, CancellationToken ct)
    {
        var account = await unitOfWork.ProfileQueryRepository.GetAccountAsync(query.UserId, ct);

        return account is null
            ? UserErrors.InvalidCredentials()
            : account;
    }
}

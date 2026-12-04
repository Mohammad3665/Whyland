namespace Whyland.Application.Features.Auth.Queries.PasswordState;

/// <summary>Handles <see cref="GetPasswordPageStateQuery"/> by reading the stored account row.</summary>
/// <param name="unitOfWork">Provides the user read.</param>
public sealed class GetPasswordPageStateQueryHandler(
    IUnitOfWork unitOfWork
) : IQueryHandler<GetPasswordPageStateQuery, PasswordPageStateDto>
{
    /// <summary>Returns the two flags the pages render on.</summary>
    /// <param name="query">The query to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the password page state, or the reason the operation failed.</returns>
    public async Task<Result<PasswordPageStateDto>> Handle(GetPasswordPageStateQuery query, CancellationToken ct)
    {
        var user = await unitOfWork.UserQueryRepository.GetByIdAsync(query.UserId, ct);
        if (user is null)
            return UserErrors.InvalidCredentials();

        return new PasswordPageStateDto(
            RequiresPhoneNumber: string.IsNullOrWhiteSpace(user.PhoneNumber),
            HasPassword: !string.IsNullOrWhiteSpace(user.PasswordHash));
    }
}

namespace Whyland.Application.Features.Profile.Queries.GetPayments;

/// <summary>
/// Handles <see cref="GetProfilePaymentsQuery"/> by reading the account's payments through the profile
/// query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfilePaymentsQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfilePaymentsQuery, IReadOnlyList<ProfilePaymentItemDto>>
{
    /// <summary>Returns the payments, newest first.</summary>
    /// <param name="query">The query naming the account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The list of payments.</returns>
    public async Task<Result<IReadOnlyList<ProfilePaymentItemDto>>> Handle(
        GetProfilePaymentsQuery query,
        CancellationToken ct)
    {
        var payments = await unitOfWork.ProfileQueryRepository.GetPaymentsAsync(query.UserId, ct);
        return Result<IReadOnlyList<ProfilePaymentItemDto>>.Success(payments);
    }
}

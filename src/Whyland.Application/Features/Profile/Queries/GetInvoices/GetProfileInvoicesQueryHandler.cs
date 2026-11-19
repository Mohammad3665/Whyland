namespace Whyland.Application.Features.Profile.Queries.GetInvoices;

/// <summary>
/// Handles <see cref="GetProfileInvoicesQuery"/> by reading the account's invoices through the profile
/// query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfileInvoicesQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfileInvoicesQuery, IReadOnlyList<ProfileInvoiceItemDto>>
{
    /// <summary>Returns the invoices, newest first.</summary>
    /// <param name="query">The query naming the account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The list of invoices.</returns>
    public async Task<Result<IReadOnlyList<ProfileInvoiceItemDto>>> Handle(
        GetProfileInvoicesQuery query,
        CancellationToken ct)
    {
        var invoices = await unitOfWork.ProfileQueryRepository.GetInvoicesAsync(query.UserId, ct);
        return Result<IReadOnlyList<ProfileInvoiceItemDto>>.Success(invoices);
    }
}

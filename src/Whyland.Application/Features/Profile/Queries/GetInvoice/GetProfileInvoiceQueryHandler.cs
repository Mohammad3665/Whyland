using Whyland.Domain.Model.Commerce.Invoice.Errors;

namespace Whyland.Application.Features.Profile.Queries.GetInvoice;

/// <summary>
/// Handles <see cref="GetProfileInvoiceQuery"/> by reading one invoice through the profile query
/// repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfileInvoiceQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfileInvoiceQuery, ProfileInvoiceDetailsDto>
{
    /// <summary>
    /// Returns the invoice when it belongs to the account, or a not-found failure otherwise. The two
    /// cases read the same to the caller, so a guessed identifier discloses nothing.
    /// </summary>
    /// <param name="query">The query naming the account and the invoice.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The invoice with its lines, or an error.</returns>
    public async Task<Result<ProfileInvoiceDetailsDto>> Handle(GetProfileInvoiceQuery query, CancellationToken ct)
    {
        var invoice = await unitOfWork.ProfileQueryRepository.GetInvoiceAsync(
            query.UserId, query.InvoiceId, ct);

        return invoice is null
            ? InvoiceErrors.NotFound(query.InvoiceId)
            : invoice;
    }
}

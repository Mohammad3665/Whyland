namespace Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetDetails;

/// <summary>Handles <see cref="GetInvoiceDetailsQuery"/> by reading the invoice through the admin read side.</summary>
/// <param name="unitOfWork">Provides the invoice read repository.</param>
public sealed class GetInvoiceDetailsQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetInvoiceDetailsQuery, AdminInvoiceDetailsDto>
{
    /// <summary>Returns the invoice details, or a not-found failure.</summary>
    /// <param name="query">The invoice to read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the admin invoice details, or the reason the operation failed.</returns>
    public async Task<Result<AdminInvoiceDetailsDto>> Handle(GetInvoiceDetailsQuery query, CancellationToken ct)
    {
        var details = await unitOfWork.InvoiceQueryRepository.GetDetailsAsync(query.InvoiceId, ct);

        return details is null ? InvoiceErrors.NotFound(query.InvoiceId) : details;
    }
}

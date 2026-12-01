using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Application.Common.Abstractions.Reporting;
using Whyland.Application.Common.Reporting;
using Whyland.Application.Features.Settings.Queries.GetPublicSnapshot;

namespace Whyland.Application.Features.Profile.Queries.GetInvoicePdf;

/// <summary>
/// Handles <see cref="GetInvoicePdfQuery"/>: reads the invoice through the account-scoped profile
/// repository and hands its snapshot to the configured renderer (s10.4).
/// </summary>
/// <remarks>
/// The ownership check happens in the read itself, so an invoice that belongs to somebody else is
/// answered exactly like one that does not exist.
/// </remarks>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
/// <param name="renderer">Turns the invoice snapshot into a PDF.</param>
/// <param name="cache">Resolves the cached site branding snapshot.</param>
public sealed class GetInvoicePdfQueryHandler(
    IUnitOfWork unitOfWork,
    IInvoiceRenderer renderer,
    ICacheService cache)
    : IQueryHandler<GetInvoicePdfQuery, InvoicePdfFile>
{
    /// <summary>
    /// Renders the invoice when it belongs to the account, or reports not-found otherwise.
    /// </summary>
    /// <param name="query">The query naming the account and the invoice.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The PDF file, or an error.</returns>
    public async Task<Result<InvoicePdfFile>> Handle(GetInvoicePdfQuery query, CancellationToken ct)
    {
        var invoice = await unitOfWork.ProfileQueryRepository.GetInvoiceAsync(
            query.UserId, query.InvoiceId, ct);

        if (invoice is null)
            return InvoiceErrors.NotFound(query.InvoiceId);

        var settings = await SiteSettingsSnapshotReader.GetAsync(unitOfWork, cache, ct);

        var content = await renderer.RenderPdfAsync(InvoiceDocument.From(invoice, settings.SiteTitle), ct);

        return new InvoicePdfFile(content, $"invoice-{invoice.InvoiceNumber}.pdf");
    }
}

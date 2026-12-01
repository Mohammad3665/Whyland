using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Application.Common.Abstractions.Reporting;
using Whyland.Application.Common.Reporting;
using Whyland.Application.Features.Settings.Queries.GetPublicSnapshot;

namespace Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetPdf;

/// <summary>
/// Handles <see cref="GetAdminInvoicePdfQuery"/>: reads the invoice snapshot through the admin read
/// side and hands it to the configured renderer (s10.4).
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to invoice query data.</param>
/// <param name="renderer">Turns the invoice snapshot into a PDF.</param>
/// <param name="cache">Resolves the cached site branding snapshot.</param>
public sealed class GetAdminInvoicePdfQueryHandler(
    IUnitOfWork unitOfWork,
    IInvoiceRenderer renderer,
    ICacheService cache)
    : IQueryHandler<GetAdminInvoicePdfQuery, AdminInvoicePdfFile>
{
    /// <summary>Renders the invoice, or reports not-found when it does not exist.</summary>
    /// <param name="query">The invoice to render.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The PDF file, or an error.</returns>
    public async Task<Result<AdminInvoicePdfFile>> Handle(GetAdminInvoicePdfQuery query, CancellationToken ct)
    {
        var invoice = await unitOfWork.InvoiceQueryRepository.GetDetailsAsync(query.InvoiceId, ct);

        if (invoice is null)
            return InvoiceErrors.NotFound(query.InvoiceId);

        var settings = await SiteSettingsSnapshotReader.GetAsync(unitOfWork, cache, ct);

        var content = await renderer.RenderPdfAsync(InvoiceDocument.From(invoice, settings.SiteTitle), ct);

        return new AdminInvoicePdfFile(content, $"invoice-{invoice.InvoiceNumber}.pdf");
    }
}

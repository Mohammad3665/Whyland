using Whyland.Application.Common.Reporting;

namespace Whyland.Application.Common.Abstractions.Reporting;

/// <summary>
/// Renders an invoice snapshot to a PDF (s10.4.4).
/// </summary>
/// <remarks>
/// The port lives in the Application layer and the PDF library lives behind it in Infrastructure, so
/// the Domain layer never references QuestPDF, Stimulsoft or FastReport (s10.4.1). The implementation
/// can be replaced without touching the invoice model or the handlers that read it.
/// </remarks>
public interface IInvoiceRenderer
{
    /// <summary>
    /// Renders <paramref name="document"/> as a PDF file.
    /// </summary>
    /// <param name="document">The invoice snapshot to render.</param>
    /// <param name="cancellationToken">A token to cancel the rendering.</param>
    /// <returns>The PDF bytes.</returns>
    Task<byte[]> RenderPdfAsync(InvoiceDocument document, CancellationToken cancellationToken = default);
}

using Whyland.Application.Common.Reporting;

namespace Whyland.Application.Common.Abstractions.Reporting;

/// <summary>Renders an invoice snapshot to a PDF.</summary>
public interface IInvoiceRenderer
{
    /// <summary>Renders <paramref name="document"/> as a PDF file.</summary>
    /// <param name="document">The invoice snapshot to render.</param>
    /// <param name="cancellationToken">A token to cancel the rendering.</param>
    /// <returns>The PDF bytes.</returns>
    Task<byte[]> RenderPdfAsync(InvoiceDocument document, CancellationToken cancellationToken = default);
}

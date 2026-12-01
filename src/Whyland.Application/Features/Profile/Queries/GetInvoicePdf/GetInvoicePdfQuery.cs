namespace Whyland.Application.Features.Profile.Queries.GetInvoicePdf;

/// <summary>
/// Query that renders one invoice of the signed-in account as a PDF file.
/// </summary>
/// <param name="UserId">The account the invoice must belong to.</param>
/// <param name="InvoiceId">The invoice to render.</param>
public sealed record GetInvoicePdfQuery(UserId UserId, InvoiceId InvoiceId)
    : IQuery<InvoicePdfFile>;

/// <summary>A rendered invoice file, ready to be written to the response.</summary>
/// <param name="Content">The PDF bytes.</param>
/// <param name="FileName">The name the browser saves the file under.</param>
public sealed record InvoicePdfFile(byte[] Content, string FileName);

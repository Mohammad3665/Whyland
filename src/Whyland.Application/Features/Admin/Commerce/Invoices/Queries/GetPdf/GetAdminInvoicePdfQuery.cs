namespace Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetPdf;

/// <summary>
/// Query that renders one invoice as a PDF for the administration panel (s10.4). Unlike the customer
/// query it is not scoped by an account: the operator holds the invoice permission instead.
/// </summary>
/// <param name="InvoiceId">The invoice to render.</param>
public sealed record GetAdminInvoicePdfQuery(InvoiceId InvoiceId) : IQuery<AdminInvoicePdfFile>;

/// <summary>The rendered invoice document handed to the browser as a download.</summary>
/// <param name="Content">The PDF bytes.</param>
/// <param name="FileName">The name the browser saves the file under.</param>
public sealed record AdminInvoicePdfFile(byte[] Content, string FileName);

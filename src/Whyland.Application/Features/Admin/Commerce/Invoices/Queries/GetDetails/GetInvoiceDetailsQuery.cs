namespace Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetDetails;

/// <summary>
/// Query behind the invoice-details modal of the admin list (s8.4): one invoice with the customer,
/// money and gateway snapshots it was issued with.
/// </summary>
/// <param name="InvoiceId">The invoice the modal is showing.</param>
public sealed record GetInvoiceDetailsQuery(InvoiceId InvoiceId) : IQuery<AdminInvoiceDetailsDto>;

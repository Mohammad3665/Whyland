namespace Whyland.Application.Features.Profile.Queries.GetInvoice;

/// <summary>
/// Query that returns one invoice of the signed-in account together with the lines it was issued for.
/// </summary>
/// <param name="UserId">The account the invoice must belong to.</param>
/// <param name="InvoiceId">The invoice to read.</param>
public sealed record GetProfileInvoiceQuery(UserId UserId, InvoiceId InvoiceId)
    : IQuery<ProfileInvoiceDetailsDto>;

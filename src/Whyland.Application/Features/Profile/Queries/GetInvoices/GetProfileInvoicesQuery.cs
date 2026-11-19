namespace Whyland.Application.Features.Profile.Queries.GetInvoices;

/// <summary>
/// Query that returns the signed-in account's invoices, for the «فاکتورها» page.
/// </summary>
/// <param name="UserId">The account whose invoices are read.</param>
public sealed record GetProfileInvoicesQuery(UserId UserId) : IQuery<IReadOnlyList<ProfileInvoiceItemDto>>;

namespace Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetFilterFields;

/// <summary>
/// Query that returns the fields the admin invoice list can be filtered on.
/// </summary>
public sealed record GetInvoiceFilterFieldsQuery : IQuery<IReadOnlyList<FilterFieldDto>>;

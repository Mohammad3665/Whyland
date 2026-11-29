namespace Whyland.Application.Features.Admin.Commerce.Payments.Queries.GetFilterFields;

/// <summary>Query that returns the fields the admin payment list's generic filter picker offers.</summary>
public sealed record GetPaymentFilterFieldsQuery : IQuery<IReadOnlyList<FilterFieldDto>>;

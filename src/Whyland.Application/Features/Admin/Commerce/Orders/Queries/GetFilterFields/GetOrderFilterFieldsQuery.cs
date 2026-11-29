namespace Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetFilterFields;

/// <summary>Query that returns the fields the admin order list's generic filter picker offers.</summary>
public sealed record GetOrderFilterFieldsQuery : IQuery<IReadOnlyList<FilterFieldDto>>;

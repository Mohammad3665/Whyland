namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Returns the filterable field catalog for the admin support inbox DataTable.</summary>
public sealed record GetTicketFilterFieldsQuery : IQuery<IReadOnlyList<FilterFieldDto>>;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Returns full ticket conversation details and customer metadata for the admin panel.</summary>
/// <param name="TicketId">Ticket GUID identifier.</param>
public sealed record GetAdminTicketDetailsQuery(TicketId TicketId) : IQuery<AdminTicketDetailsDto>;

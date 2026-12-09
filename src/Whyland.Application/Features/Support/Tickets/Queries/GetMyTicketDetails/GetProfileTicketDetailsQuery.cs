namespace Whyland.Application.Features.Support.Tickets.Queries.GetMyTicketDetails;

/// <summary>Returns full conversation thread details for a ticket owned by <paramref name="UserId"/>.</summary>
/// <param name="UserId">Owning customer identifier.</param>
/// <param name="TicketId">Ticket GUID identifier.</param>
public sealed record GetProfileTicketDetailsQuery(
    UserId UserId,
    TicketId TicketId) : IQuery<ProfileTicketDetailsDto>;

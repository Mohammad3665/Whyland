namespace Whyland.Application.Features.Support.Tickets.Commands.CloseMyTicket;

/// <summary>Closes a ticket owned by <paramref name="UserId"/>.</summary>
/// <param name="UserId">Signed-in customer identifier.</param>
/// <param name="TicketId">Target ticket GUID.</param>
public sealed record CloseCustomerTicketCommand(
    UserId UserId,
    TicketId TicketId) : ICommand;

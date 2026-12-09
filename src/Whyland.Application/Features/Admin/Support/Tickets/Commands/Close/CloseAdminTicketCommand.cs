namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Closes an open ticket on behalf of support staff.</summary>
/// <param name="TicketId">Target ticket GUID.</param>
/// <param name="StaffId">Support agent closing the ticket.</param>
public sealed record CloseAdminTicketCommand(
    TicketId TicketId,
    UserId StaffId) : ICommand;

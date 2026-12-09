namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Soft-deletes a support ticket into the admin trash.</summary>
/// <param name="TicketId">Target ticket GUID.</param>
public sealed record DeleteTicketCommand(TicketId TicketId) : ICommand;

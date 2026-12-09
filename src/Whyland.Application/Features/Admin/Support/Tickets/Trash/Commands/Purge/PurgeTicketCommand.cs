namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Permanently deletes a soft-deleted ticket along with all its messages and stored attachment files.</summary>
/// <param name="Id">Ticket GUID identifier.</param>
public sealed record PurgeTicketCommand(TicketId Id) : ICommand;

namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Restores a soft-deleted ticket back to the live inbox.</summary>
/// <param name="Id">Ticket GUID identifier.</param>
public sealed record RestoreTicketCommand(TicketId Id) : ICommand;

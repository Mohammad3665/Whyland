namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Manually overrides the priority of an open ticket.</summary>
/// <param name="TicketId">Target ticket GUID.</param>
/// <param name="Priority">New ticket priority.</param>
public sealed record ChangeTicketPriorityCommand(
    TicketId TicketId,
    TicketPriority Priority) : ICommand;

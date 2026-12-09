namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Soft-deletes a support topic when it has no open tickets.</summary>
/// <param name="Id">Topic identifier.</param>
public sealed record DeleteTicketTopicCommand(TicketTopicId Id) : ICommand;

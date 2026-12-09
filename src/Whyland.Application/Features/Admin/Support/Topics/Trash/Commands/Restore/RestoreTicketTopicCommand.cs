namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Restores a soft-deleted support topic.</summary>
/// <param name="Id">Topic identifier.</param>
public sealed record RestoreTicketTopicCommand(TicketTopicId Id) : ICommand;

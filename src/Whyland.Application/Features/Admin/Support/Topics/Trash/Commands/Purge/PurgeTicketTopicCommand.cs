namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Permanently deletes a soft-deleted support topic when unreferenced.</summary>
/// <param name="Id">Topic identifier.</param>
public sealed record PurgeTicketTopicCommand(TicketTopicId Id) : ICommand;

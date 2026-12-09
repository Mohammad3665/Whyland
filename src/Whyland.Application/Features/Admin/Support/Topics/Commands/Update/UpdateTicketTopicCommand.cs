namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Updates an existing support topic.</summary>
/// <param name="Id">Topic identifier.</param>
/// <param name="Title">New topic title.</param>
/// <param name="Priority">New default priority for future tickets.</param>
/// <param name="IsActive">Whether the topic is selectable.</param>
/// <param name="DisplayOrder">Ordering weight within the department.</param>
public sealed record UpdateTicketTopicCommand(
    TicketTopicId Id,
    string Title,
    TicketPriority Priority,
    bool IsActive,
    int DisplayOrder) : ICommand;

namespace Whyland.Application.Features.Support.Tickets.Commands.CreateTicket;

/// <summary>Opens a new support ticket for the signed-in customer, snapshotting priority from the selected topic.</summary>
/// <param name="UserId">Customer account identifier.</param>
/// <param name="DepartmentId">Selected active department.</param>
/// <param name="TopicId">Selected active topic belonging to <paramref name="DepartmentId"/>.</param>
/// <param name="Subject">Plain-text ticket subject.</param>
/// <param name="Body">Required plain-text initial message.</param>
/// <param name="Attachments">Optional uploaded files.</param>
public sealed record CreateTicketCommand(
    UserId UserId,
    TicketDepartmentId DepartmentId,
    TicketTopicId TopicId,
    string Subject,
    string Body,
    IReadOnlyList<TicketAttachmentUpload>? Attachments = null) : ICommand<TicketId>;

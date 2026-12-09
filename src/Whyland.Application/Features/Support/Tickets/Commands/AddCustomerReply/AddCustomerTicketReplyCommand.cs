namespace Whyland.Application.Features.Support.Tickets.Commands.AddCustomerReply;

/// <summary>Appends a customer reply (and reopens a closed ticket if still within the 7-day window).</summary>
/// <param name="UserId">Signed-in customer identifier.</param>
/// <param name="CustomerFullName">Customer display name for real-time thread pushes.</param>
/// <param name="TicketId">Target ticket GUID.</param>
/// <param name="Body">Required plain-text reply body.</param>
/// <param name="Attachments">Optional uploaded files.</param>
public sealed record AddCustomerTicketReplyCommand(
    UserId UserId,
    string CustomerFullName,
    TicketId TicketId,
    string Body,
    IReadOnlyList<TicketAttachmentUpload>? Attachments = null) : ICommand<TicketMessageItemDto>;

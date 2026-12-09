using Whyland.Application.Features.Support;

namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Appends a support agent reply to an open ticket, moving it to <see cref="TicketStatus.Answered"/>.</summary>
/// <param name="TicketId">Target ticket GUID.</param>
/// <param name="StaffId">Signed-in staff user identifier.</param>
/// <param name="StaffFullName">Real full name of the staff member (shown to staff, masked for customers).</param>
/// <param name="Body">Required plain-text reply body.</param>
/// <param name="Attachments">Optional uploaded files.</param>
public sealed record AddStaffTicketReplyCommand(
    TicketId TicketId,
    UserId StaffId,
    string StaffFullName,
    string Body,
    IReadOnlyList<TicketAttachmentUpload>? Attachments = null) : ICommand<TicketMessageItemDto>;

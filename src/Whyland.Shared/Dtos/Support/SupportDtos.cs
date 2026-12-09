namespace Whyland.Shared.Dtos.Support;

#region Departments & Topics

/// <summary>One support department row in the admin management table.</summary>
/// <param name="Id">Department identifier.</param>
/// <param name="Name">Display name of the department.</param>
/// <param name="Description">Optional short hint shown to customers.</param>
/// <param name="IsActive">Whether the department accepts new tickets.</param>
/// <param name="DisplayOrder">Manual ordering weight.</param>
/// <param name="TopicCount">Number of live topics defined under this department.</param>
/// <param name="OpenTicketCount">Number of live non-closed tickets currently in this department.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="UpdatedAt">UTC last-update timestamp, if any.</param>
public sealed record TicketDepartmentListItemDto(
    long Id,
    string Name,
    string? Description,
    bool IsActive,
    int DisplayOrder,
    int TopicCount,
    int OpenTicketCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>Single department snapshot used by admin edit forms and topic headers.</summary>
/// <param name="Id">Department identifier.</param>
/// <param name="Name">Display name of the department.</param>
/// <param name="Description">Optional short hint shown to customers.</param>
/// <param name="IsActive">Whether the department accepts new tickets.</param>
/// <param name="DisplayOrder">Manual ordering weight.</param>
public sealed record TicketDepartmentDto(
    long Id,
    string Name,
    string? Description,
    bool IsActive,
    int DisplayOrder);

/// <summary>One soft-deleted department row in the admin trash table.</summary>
/// <param name="Id">Department identifier.</param>
/// <param name="Name">Display name of the department.</param>
/// <param name="Description">Optional short hint.</param>
/// <param name="DisplayOrder">Ordering weight before deletion.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="DeletedAt">UTC soft-deletion timestamp.</param>
/// <param name="DeletedByName">Full name of the staff member who deleted the row.</param>
public sealed record TicketDepartmentTrashItemDto(
    long Id,
    string Name,
    string? Description,
    int DisplayOrder,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? DeletedByName);

/// <summary>One support topic row belonging to a department in the admin management view.</summary>
/// <param name="Id">Topic identifier.</param>
/// <param name="DepartmentId">Owning department identifier.</param>
/// <param name="Title">Display title of the topic.</param>
/// <param name="Priority">Numeric value of <c>TicketPriority</c> assigned to new tickets under this topic.</param>
/// <param name="IsActive">Whether the topic is available for selection.</param>
/// <param name="DisplayOrder">Manual ordering weight within the department.</param>
/// <param name="OpenTicketCount">Number of live non-closed tickets classified under this topic.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="UpdatedAt">UTC last-update timestamp, if any.</param>
public sealed record TicketTopicListItemDto(
    long Id,
    long DepartmentId,
    string Title,
    int Priority,
    bool IsActive,
    int DisplayOrder,
    int OpenTicketCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

/// <summary>One soft-deleted topic row in the admin trash view.</summary>
/// <param name="Id">Topic identifier.</param>
/// <param name="DepartmentId">Owning department identifier.</param>
/// <param name="DepartmentName">Owning department display name.</param>
/// <param name="Title">Display title of the topic.</param>
/// <param name="Priority">Numeric value of <c>TicketPriority</c>.</param>
/// <param name="DisplayOrder">Ordering weight before deletion.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="DeletedAt">UTC soft-deletion timestamp.</param>
/// <param name="DeletedByName">Full name of the staff member who deleted the row.</param>
public sealed record TicketTopicTrashItemDto(
    long Id,
    long DepartmentId,
    string DepartmentName,
    string Title,
    int Priority,
    int DisplayOrder,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? DeletedByName);

/// <summary>An active department option with its active topics, used on customer new-ticket forms and staff transfer selectors.</summary>
/// <param name="Id">Department identifier.</param>
/// <param name="Name">Display name of the department.</param>
/// <param name="Description">Optional short hint shown below the department dropdown.</param>
/// <param name="Topics">Active topics ordered by <c>DisplayOrder</c>.</param>
public sealed record TicketDepartmentWithTopicsOptionDto(
    long Id,
    string Name,
    string? Description,
    IReadOnlyList<TicketTopicOptionDto> Topics);

/// <summary>An active topic option inside <see cref="TicketDepartmentWithTopicsOptionDto"/>.</summary>
/// <param name="Id">Topic identifier.</param>
/// <param name="Title">Display title of the topic.</param>
/// <param name="Priority">Default numeric <c>TicketPriority</c> defined by the admin.</param>
public sealed record TicketTopicOptionDto(
    long Id,
    string Title,
    int Priority);

#endregion

#region Tickets & Conversation

/// <summary>One ticket row in the customer's «تیکت‌های پشتیبانی» list under their profile.</summary>
/// <param name="Id">Ticket GUID used in the route.</param>
/// <param name="Number">Human-readable ticket number (e.g. 1042).</param>
/// <param name="Subject">Ticket subject.</param>
/// <param name="DepartmentName">Current department name.</param>
/// <param name="TopicTitle">Current topic title.</param>
/// <param name="Status">Numeric value of <c>TicketStatus</c>.</param>
/// <param name="LastMessageAt">UTC time of the latest conversation message.</param>
/// <param name="CreatedAt">UTC time the ticket was opened.</param>
public sealed record ProfileTicketListItemDto(
    Guid Id,
    long Number,
    string Subject,
    string DepartmentName,
    string TopicTitle,
    int Status,
    DateTime LastMessageAt,
    DateTime CreatedAt);

/// <summary>One ticket row in the admin support inbox DataTable.</summary>
/// <param name="Id">Ticket GUID used in the details route.</param>
/// <param name="Number">Human-readable ticket number.</param>
/// <param name="Subject">Ticket subject.</param>
/// <param name="UserId">Owning customer identifier.</param>
/// <param name="CustomerName">Customer full name.</param>
/// <param name="CustomerPhone">Customer phone number, if any.</param>
/// <param name="DepartmentId">Current department identifier.</param>
/// <param name="DepartmentName">Current department display name.</param>
/// <param name="TopicId">Current topic identifier.</param>
/// <param name="TopicTitle">Current topic title.</param>
/// <param name="Priority">Numeric value of <c>TicketPriority</c>.</param>
/// <param name="Status">Numeric value of <c>TicketStatus</c>.</param>
/// <param name="LastMessageAt">UTC time of the latest conversation message.</param>
/// <param name="LastStaffReplyAt">UTC time of the latest staff reply, if any.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
public sealed record AdminTicketListItemDto(
    Guid Id,
    long Number,
    string Subject,
    Guid UserId,
    string CustomerName,
    string? CustomerPhone,
    long DepartmentId,
    string DepartmentName,
    long TopicId,
    string TopicTitle,
    int Priority,
    int Status,
    DateTime LastMessageAt,
    DateTime? LastStaffReplyAt,
    DateTime CreatedAt);

/// <summary>One soft-deleted ticket row in the admin trash DataTable.</summary>
/// <param name="Id">Ticket GUID.</param>
/// <param name="Number">Human-readable ticket number.</param>
/// <param name="Subject">Ticket subject.</param>
/// <param name="CustomerName">Customer full name.</param>
/// <param name="DepartmentName">Department display name.</param>
/// <param name="TopicTitle">Topic display title.</param>
/// <param name="Status">Numeric value of <c>TicketStatus</c> at deletion time.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="DeletedAt">UTC soft-deletion timestamp.</param>
/// <param name="DeletedByName">Full name of the staff member who deleted the ticket.</param>
public sealed record TicketTrashItemDto(
    Guid Id,
    long Number,
    string Subject,
    string CustomerName,
    string DepartmentName,
    string TopicTitle,
    int Status,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? DeletedByName);

/// <summary>One attachment metadata chip rendered on a ticket message.</summary>
/// <param name="Id">Attachment identifier used in <c>/media/support/{id}</c>.</param>
/// <param name="FileName">Sanitized display file name.</param>
/// <param name="ContentType">Verified MIME content type.</param>
/// <param name="Size">File size in bytes.</param>
public sealed record TicketAttachmentItemDto(
    long Id,
    string FileName,
    string ContentType,
    long Size);

/// <summary>One message or system timeline event inside a ticket thread.</summary>
/// <param name="Id">Message identifier.</param>
/// <param name="Type">Numeric value of <c>TicketMessageType</c> (<c>1 = Reply</c>, <c>2 = System</c>).</param>
/// <param name="IsStaff">True for staff replies and system notices.</param>
/// <param name="AuthorDisplayName">Display name shown above the bubble (masked as «پشتیبانی وایلند» in customer views).</param>
/// <param name="Body">Plain-text body.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="Attachments">Attachments belonging to this message.</param>
public sealed record TicketMessageItemDto(
    long Id,
    int Type,
    bool IsStaff,
    string AuthorDisplayName,
    string Body,
    DateTime CreatedAt,
    IReadOnlyList<TicketAttachmentItemDto> Attachments);

/// <summary>Customer-facing ticket thread view model data.</summary>
/// <param name="Id">Ticket GUID.</param>
/// <param name="Number">Human-readable ticket number.</param>
/// <param name="Subject">Ticket subject.</param>
/// <param name="DepartmentName">Current department display name.</param>
/// <param name="TopicTitle">Current topic title.</param>
/// <param name="Status">Numeric value of <c>TicketStatus</c>.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="LastMessageAt">UTC time of the latest conversation message.</param>
/// <param name="ClosedAt">UTC time the ticket was closed, when closed.</param>
/// <param name="CanReply">True when the ticket is open or within the 7-day reopen window.</param>
/// <param name="ReopenWindowDays">Configured reopen window in days, shown in the UI hint.</param>
/// <param name="Messages">Ordered conversation replies and system events.</param>
public sealed record ProfileTicketDetailsDto(
    Guid Id,
    long Number,
    string Subject,
    string DepartmentName,
    string TopicTitle,
    int Status,
    DateTime CreatedAt,
    DateTime LastMessageAt,
    DateTime? ClosedAt,
    bool CanReply,
    int ReopenWindowDays,
    IReadOnlyList<TicketMessageItemDto> Messages);

/// <summary>Admin-facing ticket thread and metadata details.</summary>
/// <param name="Id">Ticket GUID.</param>
/// <param name="Number">Human-readable ticket number.</param>
/// <param name="Subject">Ticket subject.</param>
/// <param name="UserId">Owning customer identifier.</param>
/// <param name="CustomerName">Customer full name.</param>
/// <param name="CustomerPhone">Customer phone number, if any.</param>
/// <param name="CustomerEmail">Customer email address, if any.</param>
/// <param name="DepartmentId">Current department identifier.</param>
/// <param name="DepartmentName">Current department display name.</param>
/// <param name="TopicId">Current topic identifier.</param>
/// <param name="TopicTitle">Current topic title.</param>
/// <param name="Priority">Numeric value of <c>TicketPriority</c>.</param>
/// <param name="Status">Numeric value of <c>TicketStatus</c>.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="LastMessageAt">UTC time of the latest conversation message.</param>
/// <param name="LastStaffReplyAt">UTC time of the latest staff reply, if any.</param>
/// <param name="ClosedAt">UTC time the ticket was closed, when closed.</param>
/// <param name="Messages">Ordered conversation replies and system events (with real staff names).</param>
public sealed record AdminTicketDetailsDto(
    Guid Id,
    long Number,
    string Subject,
    Guid UserId,
    string CustomerName,
    string? CustomerPhone,
    string? CustomerEmail,
    long DepartmentId,
    string DepartmentName,
    long TopicId,
    string TopicTitle,
    int Priority,
    int Status,
    DateTime CreatedAt,
    DateTime LastMessageAt,
    DateTime? LastStaffReplyAt,
    DateTime? ClosedAt,
    IReadOnlyList<TicketMessageItemDto> Messages);

/// <summary>Projection used to authorize and stream a protected support ticket attachment.</summary>
/// <param name="Id">Attachment identifier.</param>
/// <param name="TicketId">Owning ticket GUID.</param>
/// <param name="TicketOwnerId">Owning customer GUID.</param>
/// <param name="FileName">Sanitized download file name.</param>
/// <param name="StoragePath">Protected storage key on disk.</param>
/// <param name="ContentType">Verified MIME content type.</param>
/// <param name="Size">File size in bytes.</param>
public sealed record TicketAttachmentAccessDto(
    long Id,
    Guid TicketId,
    Guid TicketOwnerId,
    string FileName,
    string StoragePath,
    string ContentType,
    long Size);

#endregion

#region Realtime SignalR Payloads

/// <summary>Client-facing SignalR payload pushed when a reply or system transfer message is added to a ticket.</summary>
/// <param name="TicketId">Ticket GUID.</param>
/// <param name="Number">Human-readable ticket number.</param>
/// <param name="Status">Updated numeric <c>TicketStatus</c>.</param>
/// <param name="Priority">Current numeric <c>TicketPriority</c>.</param>
/// <param name="DepartmentId">Current department identifier.</param>
/// <param name="DepartmentName">Current department display name.</param>
/// <param name="TopicId">Current topic identifier.</param>
/// <param name="TopicTitle">Current topic title.</param>
/// <param name="LastMessageAt">UTC timestamp of the latest reply.</param>
/// <param name="LastMessageAtJalali">Formatted Jalali timestamp for immediate DOM rendering.</param>
/// <param name="Message">Audience-appropriate message payload (staff name masked for customers).</param>
/// <param name="MessageCreatedAtJalali">Formatted Jalali timestamp of the appended message.</param>
public sealed record TicketThreadMessagePushDto(
    Guid TicketId,
    long Number,
    int Status,
    int Priority,
    long DepartmentId,
    string DepartmentName,
    long TopicId,
    string TopicTitle,
    DateTime LastMessageAt,
    string LastMessageAtJalali,
    TicketMessageItemDto Message,
    string MessageCreatedAtJalali);

/// <summary>Client-facing SignalR payload pushed when a ticket's status or priority changes without a new message (e.g. closed or priority overridden).</summary>
/// <param name="TicketId">Ticket GUID.</param>
/// <param name="Number">Human-readable ticket number.</param>
/// <param name="Status">Updated numeric <c>TicketStatus</c>.</param>
/// <param name="Priority">Updated numeric <c>TicketPriority</c>.</param>
/// <param name="ClosedAt">UTC close timestamp, if closed.</param>
/// <param name="CanCustomerReply">Whether the customer may still reply (within reopen window).</param>
public sealed record TicketStateChangedPushDto(
    Guid TicketId,
    long Number,
    int Status,
    int Priority,
    DateTime? ClosedAt,
    bool CanCustomerReply);

#endregion

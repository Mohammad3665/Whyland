using Whyland.Shared.Dtos.Support;

namespace Whyland.Application.Common.Abstractions.Support;

/// <summary>Real-time notification port invoked after support ticket commands commit, pushing live thread messages, inbox updates, and unread badge counts over SignalR.</summary>
public interface ITicketNotifier
{
    /// <summary>Notifies support staff and the ticket owner that a new ticket was opened.</summary>
    /// <param name="ticketId">Newly created ticket GUID.</param>
    /// <param name="ownerUserId">Customer who opened the ticket.</param>
    /// <param name="number">Human-readable ticket number.</param>
    /// <param name="subject">Ticket subject.</param>
    /// <param name="departmentName">Selected department name.</param>
    /// <param name="topicTitle">Selected topic title.</param>
    /// <param name="priority">Effective ticket priority.</param>
    /// <param name="ct">Cancellation token.</param>
    Task NotifyTicketCreatedAsync(
        TicketId ticketId,
        UserId ownerUserId,
        long number,
        string subject,
        string departmentName,
        string topicTitle,
        TicketPriority priority,
        CancellationToken ct = default);

    /// <summary>Notifies active viewers of a ticket thread (with audience-appropriate author masking), refreshes unread badges, and notifies the staff inbox when a reply or transfer message is appended.</summary>
    /// <param name="ownerUserId">Owning customer identifier.</param>
    /// <param name="customerPayload">Thread payload with staff names masked as «پشتیبانی وایلند».</param>
    /// <param name="staffPayload">Thread payload with real staff names.</param>
    /// <param name="ct">Cancellation token.</param>
    Task NotifyMessageAddedAsync(
        UserId ownerUserId,
        TicketThreadMessagePushDto customerPayload,
        TicketThreadMessagePushDto staffPayload,
        CancellationToken ct = default);

    /// <summary>Notifies active viewers and refreshes unread badges when a ticket is closed, changed in priority, or soft-deleted/restored.</summary>
    /// <param name="ownerUserId">Owning customer identifier.</param>
    /// <param name="statePayload">Updated ticket state payload.</param>
    /// <param name="ct">Cancellation token.</param>
    Task NotifyTicketStateChangedAsync(
        UserId ownerUserId,
        TicketStateChangedPushDto statePayload,
        CancellationToken ct = default);
}

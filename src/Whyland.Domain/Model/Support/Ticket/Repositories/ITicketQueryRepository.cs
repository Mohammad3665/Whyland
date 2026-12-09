using Whyland.Domain.Model.Support.Ticket.Enums;
using Whyland.Shared.Dtos.Support;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Support.Ticket.Repositories;

/// <summary>Read-side Dapper repository contract for customer and admin ticket queries, attachment access checks, and unread badge counters.</summary>
public interface ITicketQueryRepository
{
    /// <summary>Returns a paged list of live tickets owned by <paramref name="userId"/>, optionally filtered by <paramref name="status"/>, ordered by <c>LastMessageAt DESC</c>.</summary>
    /// <param name="userId">Customer identifier.</param>
    /// <param name="status">Optional lifecycle status filter.</param>
    /// <param name="pageNumber">1-based page number.</param>
    /// <param name="pageSize">Page size.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Paged customer ticket list.</returns>
    Task<PagedResult<ProfileTicketListItemDto>> GetForUserAsync(
        UserId userId,
        TicketStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);

    /// <summary>Returns full conversation details for a customer's own ticket (masking staff names behind «پشتیبانی وایلند»), or null if the ticket does not exist or belongs to another account.</summary>
    /// <param name="userId">Customer identifier.</param>
    /// <param name="ticketId">Ticket GUID identifier.</param>
    /// <param name="utcNow">Current UTC timestamp for evaluating the reopen window.</param>
    /// <param name="reopenWindowDays">Configured reopen window in days.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Customer-facing ticket details, or null.</returns>
    Task<ProfileTicketDetailsDto?> GetDetailsForUserAsync(
        UserId userId,
        TicketId ticketId,
        DateTime utcNow,
        int reopenWindowDays,
        CancellationToken ct = default);

    /// <summary>Returns a DataTable page of live tickets for the admin support inbox, ordered by awaiting-staff first, highest priority, and oldest wait time.</summary>
    /// <param name="filter">DataTable paging, search, and sort parameters.</param>
    /// <param name="conditions">Optional generic filter conditions.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>DataTable result of admin ticket rows.</returns>
    Task<DataTableResult<AdminTicketListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);

    /// <summary>Returns soft-deleted tickets for the admin trash view.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Soft-deleted ticket rows ordered by newest deletion first.</returns>
    Task<IReadOnlyList<TicketTrashItemDto>> GetDeletedAsync(CancellationToken ct = default);

    /// <summary>Returns full conversation details and customer metadata for the admin ticket page (with real staff names).</summary>
    /// <param name="ticketId">Ticket GUID identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Admin ticket details, or null if not found.</returns>
    Task<AdminTicketDetailsDto?> GetAdminDetailsAsync(TicketId ticketId, CancellationToken ct = default);

    /// <summary>Resolves attachment storage metadata together with its owning ticket and customer id for download authorization.</summary>
    /// <param name="attachmentId">Attachment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Attachment access projection, or null if not found (or if its ticket is soft-deleted).</returns>
    Task<TicketAttachmentAccessDto?> GetAttachmentAccessAsync(
        TicketAttachmentId attachmentId,
        CancellationToken ct = default);

    /// <summary>Counts live tickets owned by <paramref name="userId"/> currently in <see cref="TicketStatus.Answered"/> (awaiting customer review).</summary>
    /// <param name="userId">Customer identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Count of answered tickets for the customer badge.</returns>
    Task<int> CountAwaitingCustomerAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Counts all live tickets currently in <see cref="TicketStatus.Open"/> or <see cref="TicketStatus.CustomerReplied"/> (awaiting staff reply).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Count of tickets awaiting support staff.</returns>
    Task<int> CountAwaitingStaffAsync(CancellationToken ct = default);
}

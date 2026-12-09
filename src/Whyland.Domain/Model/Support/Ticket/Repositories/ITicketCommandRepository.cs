using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;
using TicketMessageEntity = Whyland.Domain.Model.Support.TicketMessage.Entities.TicketMessage;

namespace Whyland.Domain.Model.Support.Ticket.Repositories;

/// <summary>Write-side repository contract for the <see cref="TicketEntity"/> aggregate root.</summary>
public interface ITicketCommandRepository
{
    /// <summary>Stages a newly created ticket aggregate (with its initial message and attachments) for insertion.</summary>
    /// <param name="ticket">The ticket aggregate to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(TicketEntity ticket, CancellationToken ct = default);

    /// <summary>Stages a newly appended reply or system message (together with its attachments) on an existing ticket without loading historical messages.</summary>
    /// <param name="message">The message created by the ticket aggregate.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddMessageAsync(TicketMessageEntity message, CancellationToken ct = default);

    /// <summary>Loads a live ticket aggregate header for mutation (appending replies, closing, transferring, changing priority, or soft-deleting).</summary>
    /// <param name="id">Ticket GUID identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked ticket aggregate, or null if not found.</returns>
    Task<TicketEntity?> GetByIdAsync(TicketId id, CancellationToken ct = default);

    /// <summary>Loads a soft-deleted ticket aggregate (including its messages and attachments so physical purge can delete stored files).</summary>
    /// <param name="id">Ticket GUID identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked trashed ticket aggregate, or null if not found.</returns>
    Task<TicketEntity?> GetDeletedWithAttachmentsByIdAsync(TicketId id, CancellationToken ct = default);

    /// <summary>Marks a tracked ticket as soft-deleted.</summary>
    /// <param name="ticket">The ticket to soft-delete.</param>
    void SoftDelete(TicketEntity ticket);

    /// <summary>Restores a tracked soft-deleted ticket.</summary>
    /// <param name="ticket">The ticket to restore.</param>
    void Restore(TicketEntity ticket);

    /// <summary>Permanently removes a soft-deleted ticket aggregate (cascading its messages and attachment rows).</summary>
    /// <param name="ticket">The ticket to purge.</param>
    void Purge(TicketEntity ticket);
}

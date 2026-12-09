using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;

namespace Whyland.Infrastructure.Persistence.Repositories.Support.Ticket;

/// <summary>EF Core write-side repository for the <see cref="Domain.Model.Support.Ticket.Entities.Ticket"/> aggregate root.</summary>
public sealed class TicketCommandRepository(WhylandDbContext context) : ITicketCommandRepository
{
    /// <inheritdoc />
    public async Task AddAsync(
        TicketEntity ticket,
        CancellationToken ct = default) =>
        await context.Tickets.AddAsync(ticket, ct);

    /// <inheritdoc />
    public async Task AddMessageAsync(
        TicketMessage message,
        CancellationToken ct = default) =>
        await context.TicketMessages.AddAsync(message, ct);

    /// <inheritdoc />
    public Task<TicketEntity?> GetByIdAsync(
        TicketId id,
        CancellationToken ct = default) =>
        context.Tickets.FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <inheritdoc />
    public Task<TicketEntity?> GetDeletedWithAttachmentsByIdAsync(
        TicketId id,
        CancellationToken ct = default) =>
        context.Tickets
            .IgnoreQueryFilters()
            .Include(x => x.Messages)
            .ThenInclude(m => m.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    /// <inheritdoc />
    public void SoftDelete(TicketEntity ticket) =>
        ticket.MarkDeleted();

    /// <inheritdoc />
    public void Restore(TicketEntity ticket) =>
        ticket.Restore();

    /// <inheritdoc />
    public void Purge(TicketEntity ticket) =>
        context.Tickets.Remove(ticket);
}

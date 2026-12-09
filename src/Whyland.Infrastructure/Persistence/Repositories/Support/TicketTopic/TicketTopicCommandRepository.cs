using TicketTopicEntity = Whyland.Domain.Model.Support.TicketTopic.Entities.TicketTopic;

namespace Whyland.Infrastructure.Persistence.Repositories.Support.TicketTopic;

/// <summary>EF Core write-side repository for <see cref="TicketTopicEntity"/>.</summary>
public sealed class TicketTopicCommandRepository(WhylandDbContext context) : ITicketTopicCommandRepository
{
    /// <inheritdoc />
    public async Task AddAsync(
        TicketTopicEntity topic,
        CancellationToken ct = default) =>
        await context.TicketTopics.AddAsync(topic, ct);

    /// <inheritdoc />
    public Task<TicketTopicEntity?> GetByIdAsync(
        TicketTopicId id,
        CancellationToken ct = default) =>
        context.TicketTopics.FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <inheritdoc />
    public Task<TicketTopicEntity?> GetDeletedByIdAsync(
        TicketTopicId id,
        CancellationToken ct = default) =>
        context.TicketTopics
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    /// <inheritdoc />
    public Task<bool> ExistsByTitleAsync(
        TicketDepartmentId departmentId,
        string title,
        TicketTopicId? excludeId = null,
        CancellationToken ct = default)
    {
        var excluded = excludeId is { } skip ? skip : (TicketTopicId?)null;
        return context.TicketTopics
            .AsNoTracking()
            .AnyAsync(
                x => x.DepartmentId == departmentId
                     && x.Title == title
                     && (excluded == null || x.Id != excluded.Value),
                ct);
    }

    /// <inheritdoc />
    public Task<bool> HasOpenTicketsAsync(TicketTopicId id, CancellationToken ct = default) =>
        context.Tickets
            .AsNoTracking()
            .AnyAsync(x => x.TopicId == id && x.Status != TicketStatus.Closed, ct);

    /// <inheritdoc />
    public Task<bool> IsReferencedAsync(TicketTopicId id, CancellationToken ct = default) =>
        context.Tickets
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(x => x.TopicId == id, ct);

    /// <inheritdoc />
    public async Task ReorderAsync(
        TicketDepartmentId departmentId,
        IReadOnlyList<TicketTopicId> orderedIds,
        CancellationToken ct = default)
    {
        if (orderedIds.Count == 0)
            return;

        var ids = orderedIds.ToList();

        // Load only the affected, live rows of this department.
        var rows = await context.TicketTopics
            .Where(x => x.DepartmentId == departmentId && ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        for (var i = 0; i < ids.Count; i++)
            if (rows.TryGetValue(ids[i], out var topic))
                topic.SetDisplayOrder(i + 1);
    }

    /// <inheritdoc />
    public void SoftDelete(TicketTopicEntity topic) =>
        topic.MarkDeleted();

    /// <inheritdoc />
    public void Restore(TicketTopicEntity topic) =>
        topic.Restore();

    /// <inheritdoc />
    public void Purge(TicketTopicEntity topic) =>
        context.TicketTopics.Remove(topic);
}

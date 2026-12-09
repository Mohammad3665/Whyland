using TicketDepartmentEntity = Whyland.Domain.Model.Support.TicketDepartment.Entities.TicketDepartment;

namespace Whyland.Infrastructure.Persistence.Repositories.Support.TicketDepartment;

/// <summary>EF Core write-side repository for <see cref="TicketDepartmentEntity"/>.</summary>
public sealed class TicketDepartmentCommandRepository(WhylandDbContext context) : ITicketDepartmentCommandRepository
{
    /// <inheritdoc />
    public async Task AddAsync(
        TicketDepartmentEntity department,
        CancellationToken ct = default) =>
        await context.TicketDepartments.AddAsync(department, ct);

    /// <inheritdoc />
    public Task<TicketDepartmentEntity?> GetByIdAsync(
        TicketDepartmentId id,
        CancellationToken ct = default) =>
        context.TicketDepartments.FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <inheritdoc />
    public Task<TicketDepartmentEntity?> GetDeletedByIdAsync(
        TicketDepartmentId id,
        CancellationToken ct = default) =>
        context.TicketDepartments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    /// <inheritdoc />
    public Task<bool> ExistsByNameAsync(
        string name,
        TicketDepartmentId? excludeId = null,
        CancellationToken ct = default)
    {
        var excluded = excludeId is { } skip ? skip : (TicketDepartmentId?)null;
        return context.TicketDepartments
            .AsNoTracking()
            .AnyAsync(x => x.Name == name && (excluded == null || x.Id != excluded.Value), ct);
    }

    /// <inheritdoc />
    public Task<bool> HasOpenTicketsAsync(TicketDepartmentId id, CancellationToken ct = default) =>
        context.Tickets
            .AsNoTracking()
            .AnyAsync(x => x.DepartmentId == id && x.Status != TicketStatus.Closed, ct);

    /// <inheritdoc />
    public async Task<bool> IsReferencedAsync(TicketDepartmentId id, CancellationToken ct = default)
    {
        var hasTopics = await context.TicketTopics
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(x => x.DepartmentId == id, ct);

        if (hasTopics)
            return true;

        return await context.Tickets
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(x => x.DepartmentId == id, ct);
    }

    /// <inheritdoc />
    public async Task ReorderAsync(
        IReadOnlyList<TicketDepartmentId> orderedIds,
        CancellationToken ct = default)
    {
        if (orderedIds.Count == 0)
            return;

        var ids = orderedIds.ToList();

        // Load only the affected, live rows (the global filter hides soft-deleted ones).
        var rows = await context.TicketDepartments
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        for (var i = 0; i < ids.Count; i++)
            if (rows.TryGetValue(ids[i], out var department))
                department.SetDisplayOrder(i + 1);
    }

    /// <inheritdoc />
    public void SoftDelete(TicketDepartmentEntity department) =>
        department.MarkDeleted();

    /// <inheritdoc />
    public void Restore(TicketDepartmentEntity department) =>
        department.Restore();

    /// <inheritdoc />
    public void Purge(TicketDepartmentEntity department) =>
        context.TicketDepartments.Remove(department);
}

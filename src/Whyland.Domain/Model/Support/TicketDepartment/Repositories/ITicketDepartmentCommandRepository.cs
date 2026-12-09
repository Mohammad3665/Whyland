using TicketDepartmentEntity = Whyland.Domain.Model.Support.TicketDepartment.Entities.TicketDepartment;

namespace Whyland.Domain.Model.Support.TicketDepartment.Repositories;

/// <summary>Write-side repository contract for <see cref="TicketDepartmentEntity"/>.</summary>
public interface ITicketDepartmentCommandRepository
{
    /// <summary>Stages a new department for insertion.</summary>
    /// <param name="department">The department entity to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(TicketDepartmentEntity department, CancellationToken ct = default);

    /// <summary>Loads a live department by identifier for mutation.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked department, or null if not found.</returns>
    Task<TicketDepartmentEntity?> GetByIdAsync(TicketDepartmentId id, CancellationToken ct = default);

    /// <summary>Loads a soft-deleted department from the trash.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked trashed department, or null if not found.</returns>
    Task<TicketDepartmentEntity?> GetDeletedByIdAsync(TicketDepartmentId id, CancellationToken ct = default);

    /// <summary>Checks whether another live department already uses <paramref name="name"/>.</summary>
    /// <param name="name">Trimmed department name.</param>
    /// <param name="excludeId">Optional department identifier to exclude during updates.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a duplicate live department exists.</returns>
    Task<bool> ExistsByNameAsync(string name, TicketDepartmentId? excludeId = null, CancellationToken ct = default);

    /// <summary>Checks whether the department currently has any live non-closed tickets.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when at least one open ticket belongs to the department.</returns>
    Task<bool> HasOpenTicketsAsync(TicketDepartmentId id, CancellationToken ct = default);

    /// <summary>Checks whether any topics or tickets (including soft-deleted rows) reference this department, preventing physical purge.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when referenced.</returns>
    Task<bool> IsReferencedAsync(TicketDepartmentId id, CancellationToken ct = default);

    /// <summary>Stages a new DisplayOrder 1..n over the given departments in visual order; unknown ids are skipped.</summary>
    /// <param name="orderedIds">Department identifiers in the desired order.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ReorderAsync(IReadOnlyList<TicketDepartmentId> orderedIds, CancellationToken ct = default);

    /// <summary>Marks a tracked department as soft-deleted.</summary>
    /// <param name="department">The department to soft-delete.</param>
    void SoftDelete(TicketDepartmentEntity department);

    /// <summary>Restores a tracked soft-deleted department.</summary>
    /// <param name="department">The department to restore.</param>
    void Restore(TicketDepartmentEntity department);

    /// <summary>Permanently removes a soft-deleted department row.</summary>
    /// <param name="department">The department to purge.</param>
    void Purge(TicketDepartmentEntity department);
}

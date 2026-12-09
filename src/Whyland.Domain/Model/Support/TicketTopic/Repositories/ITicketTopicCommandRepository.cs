using TicketTopicEntity = Whyland.Domain.Model.Support.TicketTopic.Entities.TicketTopic;

namespace Whyland.Domain.Model.Support.TicketTopic.Repositories;

/// <summary>Write-side repository contract for <see cref="TicketTopicEntity"/>.</summary>
public interface ITicketTopicCommandRepository
{
    /// <summary>Stages a new topic for insertion.</summary>
    /// <param name="topic">The topic entity to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(TicketTopicEntity topic, CancellationToken ct = default);

    /// <summary>Loads a live topic by identifier for mutation or validation.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked topic, or null if not found.</returns>
    Task<TicketTopicEntity?> GetByIdAsync(TicketTopicId id, CancellationToken ct = default);

    /// <summary>Loads a soft-deleted topic from the trash.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked trashed topic, or null if not found.</returns>
    Task<TicketTopicEntity?> GetDeletedByIdAsync(TicketTopicId id, CancellationToken ct = default);

    /// <summary>Checks whether another live topic in the same department already uses <paramref name="title"/>.</summary>
    /// <param name="departmentId">Owning department identifier.</param>
    /// <param name="title">Trimmed topic title.</param>
    /// <param name="excludeId">Optional topic identifier to exclude during updates.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a duplicate live topic exists in that department.</returns>
    Task<bool> ExistsByTitleAsync(
        TicketDepartmentId departmentId,
        string title,
        TicketTopicId? excludeId = null,
        CancellationToken ct = default);

    /// <summary>Checks whether the topic currently has any live non-closed tickets.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when at least one open ticket uses this topic.</returns>
    Task<bool> HasOpenTicketsAsync(TicketTopicId id, CancellationToken ct = default);

    /// <summary>Checks whether any tickets (including soft-deleted rows) reference this topic, preventing physical purge.</summary>
    /// <param name="id">Topic identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when referenced.</returns>
    Task<bool> IsReferencedAsync(TicketTopicId id, CancellationToken ct = default);

    /// <summary>Stages a new DisplayOrder 1..n over the given topics of one department in visual order; unknown or foreign ids are skipped.</summary>
    /// <param name="departmentId">Owning department identifier.</param>
    /// <param name="orderedIds">Topic identifiers in the desired order.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ReorderAsync(
        TicketDepartmentId departmentId,
        IReadOnlyList<TicketTopicId> orderedIds,
        CancellationToken ct = default);

    /// <summary>Marks a tracked topic as soft-deleted.</summary>
    /// <param name="topic">The topic to soft-delete.</param>
    void SoftDelete(TicketTopicEntity topic);

    /// <summary>Restores a tracked soft-deleted topic.</summary>
    /// <param name="topic">The topic to restore.</param>
    void Restore(TicketTopicEntity topic);

    /// <summary>Permanently removes a soft-deleted topic row.</summary>
    /// <param name="topic">The topic to purge.</param>
    void Purge(TicketTopicEntity topic);
}

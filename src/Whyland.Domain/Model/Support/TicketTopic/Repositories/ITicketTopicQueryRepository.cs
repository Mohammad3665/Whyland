using Whyland.Shared.Dtos.Support;

namespace Whyland.Domain.Model.Support.TicketTopic.Repositories;

/// <summary>Read-side Dapper repository contract for support topics.</summary>
public interface ITicketTopicQueryRepository
{
    /// <summary>Returns all live topics belonging to <paramref name="departmentId"/> ordered by <c>DisplayOrder</c>.</summary>
    /// <param name="departmentId">Owning department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Ordered list of topics for the department.</returns>
    Task<IReadOnlyList<TicketTopicListItemDto>> GetByDepartmentAsync(
        TicketDepartmentId departmentId,
        CancellationToken ct = default);

    /// <summary>Returns soft-deleted topics across all departments (or optionally filtered by department), newest deletion first.</summary>
    /// <param name="departmentId">Optional department filter.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Trashed topic items.</returns>
    Task<IReadOnlyList<TicketTopicTrashItemDto>> GetDeletedAsync(
        TicketDepartmentId? departmentId = null,
        CancellationToken ct = default);
}

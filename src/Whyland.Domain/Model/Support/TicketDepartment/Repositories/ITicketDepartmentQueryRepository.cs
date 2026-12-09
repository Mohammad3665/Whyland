using Whyland.Shared.Dtos.Support;

namespace Whyland.Domain.Model.Support.TicketDepartment.Repositories;

/// <summary>Read-side Dapper repository contract for support departments and active department/topic trees.</summary>
public interface ITicketDepartmentQueryRepository
{
    /// <summary>Returns all live departments ordered by <c>DisplayOrder</c>, including topic and open-ticket counts.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Ordered list of live departments.</returns>
    Task<IReadOnlyList<TicketDepartmentListItemDto>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Returns a single live department by identifier.</summary>
    /// <param name="id">Department identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The department DTO, or null when not found.</returns>
    Task<TicketDepartmentDto?> GetByIdAsync(TicketDepartmentId id, CancellationToken ct = default);

    /// <summary>Returns soft-deleted departments ordered by newest deletion first.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Trashed department items.</returns>
    Task<IReadOnlyList<TicketDepartmentTrashItemDto>> GetDeletedAsync(CancellationToken ct = default);

    /// <summary>Returns active departments that have at least one active topic, together with their ordered active topics.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Active department/topic tree for ticket creation and transfers.</returns>
    Task<IReadOnlyList<TicketDepartmentWithTopicsOptionDto>> GetActiveWithTopicsAsync(CancellationToken ct = default);
}

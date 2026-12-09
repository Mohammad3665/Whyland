namespace Whyland.Application.Features.Admin.Support.Topics.Trash;

/// <summary>Returns soft-deleted support topics, optionally scoped to one department.</summary>
/// <param name="DepartmentId">Optional department filter.</param>
public sealed record GetDeletedTicketTopicsQuery(TicketDepartmentId? DepartmentId = null)
    : IQuery<IReadOnlyList<TicketTopicTrashItemDto>>;

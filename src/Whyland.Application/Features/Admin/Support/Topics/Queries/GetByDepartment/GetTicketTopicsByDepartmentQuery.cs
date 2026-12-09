namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Returns all live topics defined under <paramref name="DepartmentId"/>.</summary>
/// <param name="DepartmentId">Owning department identifier.</param>
public sealed record GetTicketTopicsByDepartmentQuery(TicketDepartmentId DepartmentId)
    : IQuery<IReadOnlyList<TicketTopicListItemDto>>;

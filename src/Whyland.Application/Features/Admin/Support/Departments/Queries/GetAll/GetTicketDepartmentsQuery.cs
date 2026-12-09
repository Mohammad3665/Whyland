namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Returns all live support departments ordered by <c>DisplayOrder</c>.</summary>
public sealed record GetTicketDepartmentsQuery : IQuery<IReadOnlyList<TicketDepartmentListItemDto>>;

namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Returns soft-deleted support departments.</summary>
public sealed record GetDeletedTicketDepartmentsQuery : IQuery<IReadOnlyList<TicketDepartmentTrashItemDto>>;

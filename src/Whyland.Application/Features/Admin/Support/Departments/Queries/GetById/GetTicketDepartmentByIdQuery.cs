namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Returns one live support department by identifier.</summary>
/// <param name="Id">Department identifier.</param>
public sealed record GetTicketDepartmentByIdQuery(TicketDepartmentId Id) : IQuery<TicketDepartmentDto>;

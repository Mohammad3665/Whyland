namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Soft-deletes a support department when it has no open tickets.</summary>
/// <param name="Id">Department identifier.</param>
public sealed record DeleteTicketDepartmentCommand(TicketDepartmentId Id) : ICommand;

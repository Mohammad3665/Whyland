namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Restores a soft-deleted support department.</summary>
/// <param name="Id">Department identifier.</param>
public sealed record RestoreTicketDepartmentCommand(TicketDepartmentId Id) : ICommand;

namespace Whyland.Application.Features.Admin.Support.Departments.Trash;

/// <summary>Permanently deletes a soft-deleted support department when unreferenced.</summary>
/// <param name="Id">Department identifier.</param>
public sealed record PurgeTicketDepartmentCommand(TicketDepartmentId Id) : ICommand;

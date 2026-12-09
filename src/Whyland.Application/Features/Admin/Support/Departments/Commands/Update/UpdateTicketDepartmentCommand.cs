namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Updates an existing support department.</summary>
/// <param name="Id">Department identifier.</param>
/// <param name="Name">New department name.</param>
/// <param name="Description">Optional short hint.</param>
/// <param name="IsActive">Whether the department accepts new tickets.</param>
/// <param name="DisplayOrder">Manual ordering weight.</param>
public sealed record UpdateTicketDepartmentCommand(
    TicketDepartmentId Id,
    string Name,
    string? Description,
    bool IsActive,
    int DisplayOrder) : ICommand;

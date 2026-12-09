namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Creates a new support department.</summary>
/// <param name="Name">Unique department name.</param>
/// <param name="Description">Optional short hint shown to customers.</param>
/// <param name="IsActive">Whether the department accepts new tickets.</param>
/// <param name="DisplayOrder">Manual ordering weight.</param>
public sealed record CreateTicketDepartmentCommand(
    string Name,
    string? Description,
    bool IsActive,
    int DisplayOrder) : ICommand<TicketDepartmentId>;

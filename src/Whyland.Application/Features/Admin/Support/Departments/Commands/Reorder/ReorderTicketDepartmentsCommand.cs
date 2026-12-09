using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;

namespace Whyland.Application.Features.Admin.Support.Departments;

/// <summary>Command that persists a new DisplayOrder sequence for the support departments list.</summary>
/// <param name="OrderedIds">The department identifiers in the desired visual order; index + 1 becomes DisplayOrder.</param>
public sealed record ReorderTicketDepartmentsCommand(IReadOnlyList<TicketDepartmentId> OrderedIds) : ICommand;

using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using Whyland.Domain.Model.Support.TicketTopic.Identifiers;

namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Command that persists a new DisplayOrder sequence for the topics of one department.</summary>
/// <param name="DepartmentId">The owning department identifier; topics from other departments are ignored.</param>
/// <param name="OrderedIds">The topic identifiers in the desired visual order; index + 1 becomes DisplayOrder.</param>
public sealed record ReorderTicketTopicsCommand(
    TicketDepartmentId DepartmentId,
    IReadOnlyList<TicketTopicId> OrderedIds) : ICommand;

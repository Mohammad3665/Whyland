namespace Whyland.Application.Features.Admin.Support.Topics;

/// <summary>Creates a new prioritized support topic under a department.</summary>
/// <param name="DepartmentId">Owning department identifier.</param>
/// <param name="Title">Unique topic title within the department.</param>
/// <param name="Priority">Default priority assigned to tickets opened under this topic.</param>
/// <param name="IsActive">Whether the topic is selectable.</param>
/// <param name="DisplayOrder">Ordering weight within the department.</param>
public sealed record CreateTicketTopicCommand(
    TicketDepartmentId DepartmentId,
    string Title,
    TicketPriority Priority,
    bool IsActive,
    int DisplayOrder) : ICommand<TicketTopicId>;

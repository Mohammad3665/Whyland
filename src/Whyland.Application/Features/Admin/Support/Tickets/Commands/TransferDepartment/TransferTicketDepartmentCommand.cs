namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Transfers an open ticket to a target department and topic, updates its priority, and appends a system timeline notice visible to the customer.</summary>
/// <param name="TicketId">Target ticket GUID.</param>
/// <param name="TargetDepartmentId">Selected active destination department.</param>
/// <param name="TargetTopicId">Selected active destination topic belonging to <paramref name="TargetDepartmentId"/>.</param>
/// <param name="OverridePriority">Optional priority override; when null, the target topic's default priority is used.</param>
/// <param name="StaffId">Support agent performing the transfer.</param>
/// <param name="StaffFullName">Support agent display name for staff views.</param>
public sealed record TransferTicketDepartmentCommand(
    TicketId TicketId,
    TicketDepartmentId TargetDepartmentId,
    TicketTopicId TargetTopicId,
    TicketPriority? OverridePriority,
    UserId StaffId,
    string StaffFullName) : ICommand<TicketMessageItemDto>;

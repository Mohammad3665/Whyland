namespace Whyland.Application.Features.Support.Tickets.Queries.GetDepartmentOptions;

/// <summary>Returns active support departments that own at least one active topic, together with their ordered active topics.</summary>
public sealed record GetSupportDepartmentOptionsQuery : IQuery<IReadOnlyList<TicketDepartmentWithTopicsOptionDto>>;

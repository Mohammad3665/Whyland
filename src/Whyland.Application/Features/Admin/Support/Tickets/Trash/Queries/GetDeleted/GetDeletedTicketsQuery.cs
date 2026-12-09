namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Returns soft-deleted tickets for the admin trash view.</summary>
public sealed record GetDeletedTicketsQuery : IQuery<IReadOnlyList<TicketTrashItemDto>>;

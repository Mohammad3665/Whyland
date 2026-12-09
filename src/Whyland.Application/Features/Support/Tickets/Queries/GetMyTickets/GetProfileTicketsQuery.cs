namespace Whyland.Application.Features.Support.Tickets.Queries.GetMyTickets;

/// <summary>Returns a paged list of support tickets opened by <paramref name="UserId"/>.</summary>
/// <param name="UserId">Owning customer identifier.</param>
/// <param name="Status">Optional status filter.</param>
/// <param name="PageNumber">1-based page number.</param>
/// <param name="PageSize">Items per page (default: 10).</param>
public sealed record GetProfileTicketsQuery(
    UserId UserId,
    TicketStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 10) : IQuery<PagedResult<ProfileTicketListItemDto>>;

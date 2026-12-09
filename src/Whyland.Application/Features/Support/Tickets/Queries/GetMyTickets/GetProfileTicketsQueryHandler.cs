namespace Whyland.Application.Features.Support.Tickets.Queries.GetMyTickets;

/// <summary>Handles <see cref="GetProfileTicketsQuery"/>.</summary>
public sealed class GetProfileTicketsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetProfileTicketsQueryHandler> logger)
    : IQueryHandler<GetProfileTicketsQuery, PagedResult<ProfileTicketListItemDto>>
{
    /// <inheritdoc />
    public async Task<Result<PagedResult<ProfileTicketListItemDto>>> Handle(
        GetProfileTicketsQuery query,
        CancellationToken ct)
    {
        try
        {
            var page = await unitOfWork.TicketQueryRepository.GetForUserAsync(
                query.UserId,
                query.Status,
                query.PageNumber,
                query.PageSize,
                ct);

            return Result<PagedResult<ProfileTicketListItemDto>>.Success(page);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading profile tickets for user {UserId} failed.", query.UserId.Value);
            return TicketErrors.ListFailed();
        }
    }
}

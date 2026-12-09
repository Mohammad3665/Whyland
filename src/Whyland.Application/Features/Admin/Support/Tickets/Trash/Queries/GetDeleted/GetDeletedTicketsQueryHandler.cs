namespace Whyland.Application.Features.Admin.Support.Tickets.Trash;

/// <summary>Handles <see cref="GetDeletedTicketsQuery"/>.</summary>
public sealed class GetDeletedTicketsQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedTicketsQueryHandler> logger)
    : IQueryHandler<GetDeletedTicketsQuery, IReadOnlyList<TicketTrashItemDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TicketTrashItemDto>>> Handle(
        GetDeletedTicketsQuery query,
        CancellationToken ct)
    {
        try
        {
            var rows = await unitOfWork.TicketQueryRepository.GetDeletedAsync(ct);
            return Result<IReadOnlyList<TicketTrashItemDto>>.Success(rows);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading ticket trash failed.");
            return TicketErrors.ListFailed();
        }
    }
}

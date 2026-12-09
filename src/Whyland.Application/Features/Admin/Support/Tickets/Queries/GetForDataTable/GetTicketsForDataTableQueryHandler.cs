namespace Whyland.Application.Features.Admin.Support.Tickets;

/// <summary>Handles <see cref="GetTicketsForDataTableQuery"/>.</summary>
public sealed class GetTicketsForDataTableQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetTicketsForDataTableQueryHandler> logger)
    : IQueryHandler<GetTicketsForDataTableQuery, DataTableResult<AdminTicketListItemDto>>
{
    /// <inheritdoc />
    public async Task<Result<DataTableResult<AdminTicketListItemDto>>> Handle(
        GetTicketsForDataTableQuery query,
        CancellationToken ct)
    {
        try
        {
            var result = await unitOfWork.TicketQueryRepository.GetForDataTableAsync(
                query.Filter,
                query.Conditions,
                ct);

            return Result<DataTableResult<AdminTicketListItemDto>>.Success(result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Reading admin support ticket DataTable failed.");
            return TicketErrors.ListFailed();
        }
    }
}

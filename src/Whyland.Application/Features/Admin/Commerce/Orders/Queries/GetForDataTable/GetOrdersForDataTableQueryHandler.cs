namespace Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetForDataTable;

/// <summary>Handles <see cref="GetOrdersForDataTableQuery"/> by delegating the page lookup to the Dapper-backed query repository.</summary>
/// <param name="unitOfWork">The unit of work providing access to order query data.</param>
/// <param name="logger">The logger used to record infrastructure failures behind the mask.</param>
public sealed class GetOrdersForDataTableQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetOrdersForDataTableQueryHandler> logger)
    : IQueryHandler<GetOrdersForDataTableQuery, DataTableResult<AdminOrderListItemDto>>
{
    /// <summary>Runs the listing and returns the paged result, or a masked failure.</summary>
    /// <param name="query">The query carrying the DataTable filter.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the data table result, or the reason the operation failed.</returns>
    public async Task<Result<DataTableResult<AdminOrderListItemDto>>> Handle(
        GetOrdersForDataTableQuery query,
        CancellationToken ct)
    {
        try
        {
            var result = await unitOfWork.OrderQueryRepository.GetForDataTableAsync(
                query.Filter, query.Filters, ct);

            return Result<DataTableResult<AdminOrderListItemDto>>.Success(result);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex,
                "Data Table listing failed for Orders (Draw={Draw}, Start={Start}).",
                query.Filter.Draw, query.Filter.Start);

            return Result<DataTableResult<AdminOrderListItemDto>>.Failure(OrderErrors.ListFailed());
        }
    }
}

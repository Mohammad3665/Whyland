namespace Whyland.Application.Features.Admin.Commerce.Coupons.Queries.GetForDataTable;

/// <summary>Handles <see cref="GetCouponsForDataTableQuery"/> by delegating the page lookup to the Dapper-backed query repository.</summary>
/// <param name="unitOfWork">The unit of work providing access to coupon query data.</param>
/// <param name="logger">The logger used to record infrastructure failures behind the mask.</param>
public sealed class GetCouponsForDataTableQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetCouponsForDataTableQueryHandler> logger)
    : IQueryHandler<GetCouponsForDataTableQuery, DataTableResult<CouponListItemDto>>
{
    /// <summary>Runs the listing and returns the paged result, or a masked failure.</summary>
    /// <param name="query">The query carrying the DataTable filter and the picker conditions.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the data table result, or the reason the operation failed.</returns>
    public async Task<Result<DataTableResult<CouponListItemDto>>> Handle(
        GetCouponsForDataTableQuery query,
        CancellationToken ct)
    {
        try
        {
            var result = await unitOfWork.CouponQueryRepository.GetForDataTableAsync(
                query.Filter, query.Filters, ct);

            return Result<DataTableResult<CouponListItemDto>>.Success(result);
        }
        catch (Exception ex)
        {
            // Cancellation is the caller's decision and must propagate.
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex,
                "Data Table listing failed for Coupons (Draw={Draw}, Start={Start}).",
                query.Filter.Draw, query.Filter.Start);

            return Result<DataTableResult<CouponListItemDto>>.Failure(CouponErrors.ListFailed());
        }
    }
}

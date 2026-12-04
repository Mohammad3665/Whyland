namespace Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetDetails;

/// <summary>Handles <see cref="GetOrderDetailsQuery"/> by reading the order through the admin read side.</summary>
/// <param name="unitOfWork">Provides the order read repository.</param>
public sealed class GetOrderDetailsQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetOrderDetailsQuery, AdminOrderDetailsDto>
{
    /// <summary>Returns the order details, or a not-found failure.</summary>
    /// <param name="query">The order to read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the admin order details, or the reason the operation failed.</returns>
    public async Task<Result<AdminOrderDetailsDto>> Handle(GetOrderDetailsQuery query, CancellationToken ct)
    {
        var details = await unitOfWork.OrderQueryRepository.GetDetailsAsync(query.OrderId, ct);

        return details is null ? OrderErrors.NotFound(query.OrderId) : details;
    }
}

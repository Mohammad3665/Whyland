using Whyland.Shared.Dtos.Commerce.Admin.Orders;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Commerce.Order.Repositories;

/// <summary>Read side of the order administration pages: the paged list and one order's details.</summary>
public interface IOrderQueryRepository
{
    /// <summary>Returns one page of orders for the admin table.</summary>
    /// <param name="filter">Paging, ordering and free-text search sent by the table.</param>
    /// <param name="conditions">Extra field/operator/value conditions, ANDed with the search.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>One page of orders for the admin table.</returns>
    Task<DataTableResult<AdminOrderListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);

    /// <summary>Returns one order with its lines and its latest payment attempt, or null when it is gone.</summary>
    /// <param name="id">The order to read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<AdminOrderDetailsDto?> GetDetailsAsync(OrderId id, CancellationToken ct = default);
}

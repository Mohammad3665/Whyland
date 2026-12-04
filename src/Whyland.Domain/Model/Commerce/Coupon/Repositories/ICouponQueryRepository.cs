using Whyland.Shared.Dtos.Commerce.Admin.Coupons;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Commerce.Coupon.Repositories;

/// <summary>Read side of the coupon administration page: the paged rows of the list.</summary>
public interface ICouponQueryRepository
{
    /// <summary>Returns one page of coupons for the admin table, with the derived status computed by the same clock the checkout reads.</summary>
    /// <param name="filter">Paging, ordering and free-text search sent by the table.</param>
    /// <param name="conditions">Extra field/operator/value conditions, ANDed with the search.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>One page of coupons for the admin table, with their derived status.</returns>
    Task<DataTableResult<CouponListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);

    /// <summary>Returns the soft-deleted coupons, newest deletion first, along with historical order count and audit user display names for the coupon trash page.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The soft-deleted coupons.</returns>
    Task<IReadOnlyList<CouponTrashItemDto>> GetDeletedAsync(CancellationToken ct = default);
}

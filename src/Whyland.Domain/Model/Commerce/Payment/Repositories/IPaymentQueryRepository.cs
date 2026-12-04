using Whyland.Shared.Dtos.Commerce.Admin.Payments;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Commerce.Payment.Repositories;

/// <summary>Read side of the payment administration page: the paged list of attempts.</summary>
public interface IPaymentQueryRepository
{
    /// <summary>Returns one page of payment attempts for the admin table.</summary>
    /// <param name="filter">Paging, ordering and free-text search sent by the table.</param>
    /// <param name="conditions">Extra field/operator/value conditions, ANDed with the search.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>One page of payment attempts for the admin table.</returns>
    Task<DataTableResult<AdminPaymentListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);
}

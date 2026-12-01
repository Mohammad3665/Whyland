using Whyland.Shared.Dtos.Commerce.Admin.Invoices;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Commerce.Invoice.Repositories;

/// <summary>
/// Read side of the invoice administration page: the paged list and one invoice's frozen snapshot.
/// </summary>
/// <remarks>
/// An issued invoice is immutable (s10), so this is a read-only port: the panel browses, filters,
/// prints and downloads, and never rewrites a snapshot.
/// </remarks>
public interface IInvoiceQueryRepository
{
    /// <summary>Returns one page of invoices for the admin table.</summary>
    /// <param name="filter">Paging, ordering and free-text search sent by the table.</param>
    /// <param name="conditions">Extra field/operator/value conditions, ANDed with the search.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task<DataTableResult<AdminInvoiceListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);

    /// <summary>Returns one invoice with its lines, or null when it does not exist.</summary>
    /// <param name="id">The invoice to read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task<AdminInvoiceDetailsDto?> GetDetailsAsync(InvoiceId id, CancellationToken ct = default);
}

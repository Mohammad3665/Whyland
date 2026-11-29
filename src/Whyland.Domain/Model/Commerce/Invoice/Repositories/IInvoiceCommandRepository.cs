using InvoiceEntity = Whyland.Domain.Model.Commerce.Invoice.Entities.Invoice;

namespace Whyland.Domain.Model.Commerce.Invoice.Repositories;

/// <summary>
/// Command-side repository for the <c>Invoice</c> aggregate (s10).
/// </summary>
/// <remarks>
/// An invoice is written once and never updated, so the only write this interface offers is adding a
/// newly issued one (s10.3).
/// </remarks>
public interface IInvoiceCommandRepository
{
    /// <summary>Returns the invoice already issued for the order, or null when there is none yet.</summary>
    /// <param name="orderId">The settled order.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<InvoiceEntity?> GetByOrderAsync(OrderId orderId, CancellationToken ct = default);

    /// <summary>Stages a new invoice with its lines; persisted on SaveAsync.</summary>
    /// <param name="invoice">The invoice to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(InvoiceEntity invoice, CancellationToken ct = default);
}

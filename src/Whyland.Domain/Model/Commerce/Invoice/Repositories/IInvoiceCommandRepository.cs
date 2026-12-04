using InvoiceEntity = Whyland.Domain.Model.Commerce.Invoice.Entities.Invoice;

namespace Whyland.Domain.Model.Commerce.Invoice.Repositories;

/// <summary>Command-side repository for the <c>Invoice</c> aggregate.</summary>
public interface IInvoiceCommandRepository
{
    /// <summary>Returns the invoice already issued for the order, or null when there is none yet.</summary>
    /// <param name="orderId">The settled order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<InvoiceEntity?> GetByOrderAsync(OrderId orderId, CancellationToken ct = default);

    /// <summary>Stages a new invoice with its lines; persisted on SaveAsync.</summary>
    /// <param name="invoice">The invoice to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(InvoiceEntity invoice, CancellationToken ct = default);
}

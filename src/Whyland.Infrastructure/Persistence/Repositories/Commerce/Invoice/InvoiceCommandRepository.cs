using Whyland.Domain.Model.Commerce.Invoice.Repositories;
using InvoiceEntity = Whyland.Domain.Model.Commerce.Invoice.Entities.Invoice;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Invoice;

/// <summary>
/// The EF Core command repository for the <c>Invoice</c> aggregate. An invoice is written once; the
/// only read it offers is the one settlement needs to stay idempotent (s10.3, s9.10).
/// </summary>
public sealed class InvoiceCommandRepository(WhylandDbContext context) : IInvoiceCommandRepository
{
    /// <inheritdoc />
    public Task<InvoiceEntity?> GetByOrderAsync(OrderId orderId, CancellationToken ct = default) =>
        context.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.OrderId == orderId, ct);

    /// <inheritdoc />
    public async Task AddAsync(InvoiceEntity invoice, CancellationToken ct = default) =>
        await context.Invoices.AddAsync(invoice, ct);
}

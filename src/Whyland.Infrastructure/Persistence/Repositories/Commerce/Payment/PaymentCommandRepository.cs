using Whyland.Domain.Model.Commerce.Payment.Repositories;
using PaymentEntity = Whyland.Domain.Model.Commerce.Payment.Entities.Payment;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Payment;

/// <summary>
/// The EF Core command repository for the <c>Payment</c> aggregate, backed by the shared scoped
/// <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.
/// </summary>
public sealed class PaymentCommandRepository(WhylandDbContext context) : IPaymentCommandRepository
{
    /// <inheritdoc />
    /// <remarks>
    /// The order and its lines are loaded with the attempt because settlement needs them: the lines grant
    /// course access, and each one names the course its invoice line is frozen from. The course is
    /// included for exactly that name.
    /// </remarks>
    public Task<PaymentEntity?> GetByAuthorityAsync(string authority, CancellationToken ct = default) =>
        context.Payments
            .Include(x => x.Order)
                .ThenInclude(x => x.OrderItems)
                    .ThenInclude(x => x.Course)
            .FirstOrDefaultAsync(x => x.Authority == authority, ct);

    /// <inheritdoc />
    public Task<PaymentEntity?> GetLatestForOrderAsync(OrderId orderId, CancellationToken ct = default) =>
        context.Payments
            .Where(x => x.OrderId == orderId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);

    /// <inheritdoc />
    public Task<int> CancelPendingByOrderAsync(
        OrderId orderId,
        DateTime utcNow,
        CancellationToken ct = default) =>
        context.Payments
            .Where(x => x.OrderId == orderId && x.Status == PaymentStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, PaymentStatus.Cancelled)
                    .SetProperty(x => x.UpdatedAt, utcNow),
                ct);

    /// <inheritdoc />
    public async Task AddAsync(PaymentEntity payment, CancellationToken ct = default) =>
        await context.Payments.AddAsync(payment, ct);
}

using Whyland.Domain.Model.Commerce.Order.Repositories;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Order;

/// <summary>
/// The EF Core command repository for the <c>Order</c> aggregate, backed by the shared scoped
/// <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.
/// </summary>
public sealed class OrderCommandRepository(WhylandDbContext context) : IOrderCommandRepository
{
    /// <inheritdoc />
    public Task<OrderEntity?> GetByIdAsync(OrderId id, CancellationToken ct = default) =>
        context.Orders
            .Include(x => x.OrderItems)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <inheritdoc />
    public Task<OrderEntity?> GetPendingByUserAsync(UserId userId, CancellationToken ct = default) =>
        context.Orders
            .Include(x => x.OrderItems)
            .Where(x => x.UserId == userId && x.Status == OrderStatus.Pending)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ExpiredPendingOrder>> GetExpiredPendingAsync(
        DateTime utcNow,
        int batchSize,
        CancellationToken ct = default) =>
        await context.Orders
            .AsNoTracking()
            .Where(x => x.Status == OrderStatus.Pending
                        && x.ExpiresAt != null
                        && x.ExpiresAt <= utcNow)
            .OrderBy(x => x.ExpiresAt)
            .Take(Math.Max(1, batchSize))
            .Select(x => new ExpiredPendingOrder(x.Id, x.CouponId))
            .ToListAsync(ct);

    /// <inheritdoc />
    public async Task<bool> TryCancelIfExpiredAsync(
        OrderId orderId,
        DateTime utcNow,
        CancellationToken ct = default) =>
        await context.Orders
            .Where(x => x.Id == orderId
                        && x.Status == OrderStatus.Pending
                        && x.ExpiresAt != null
                        && x.ExpiresAt <= utcNow)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, OrderStatus.Cancelled)
                    .SetProperty(x => x.UpdatedAt, utcNow),
                ct) == 1;

    /// <inheritdoc />
    public async Task<bool> TryMarkPaidAsync(
        OrderId orderId,
        DateTime utcNow,
        CancellationToken ct = default) =>
        await context.Orders
            .Where(x => x.Id == orderId
                        && x.Status == OrderStatus.Pending
                        && (x.ExpiresAt == null || x.ExpiresAt > utcNow))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, OrderStatus.Paid)
                    .SetProperty(x => x.PaidAt, utcNow)
                    .SetProperty(x => x.UpdatedAt, utcNow),
                ct) == 1;

    /// <inheritdoc />
    public async Task<bool> TryMarkFailedAsync(
        OrderId orderId,
        DateTime utcNow,
        CancellationToken ct = default) =>
        await context.Orders
            .Where(x => x.Id == orderId && x.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.Status, OrderStatus.Failed)
                    .SetProperty(x => x.UpdatedAt, utcNow),
                ct) == 1;

    /// <inheritdoc />
    public async Task AddAsync(OrderEntity order, CancellationToken ct = default) =>
        await context.Orders.AddAsync(order, ct);
}

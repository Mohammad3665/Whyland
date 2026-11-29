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
    public async Task AddAsync(OrderEntity order, CancellationToken ct = default) =>
        await context.Orders.AddAsync(order, ct);
}

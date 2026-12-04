using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Domain.Model.Commerce.Order.Repositories;

/// <summary>Lightweight projection of an expired pending order processed by the cleanup sweep.</summary>
/// <param name="Id">The order identifier.</param>
/// <param name="CouponId">The coupon reserved by the order, or null when no coupon was applied.</param>
public sealed record ExpiredPendingOrder(OrderId Id, CouponId? CouponId);

/// <summary>Command-side repository for the <c>Order</c> aggregate.</summary>
public interface IOrderCommandRepository
{
    /// <summary>Returns the tracked order with its lines, or null when it does not exist.</summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<OrderEntity?> GetByIdAsync(OrderId id, CancellationToken ct = default);

    /// <summary>Returns the account's pending order, with its lines, newest first; null when none exists.</summary>
    /// <param name="userId">The account that placed it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<OrderEntity?> GetPendingByUserAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns a bounded batch of pending, non-deleted orders whose payment window has closed (<c>ExpiresAt &lt;= utcNow</c>), oldest expiry first.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="batchSize">Maximum number of candidate orders to read.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The pending orders that have passed their payment window.</returns>
    Task<IReadOnlyList<ExpiredPendingOrder>> GetExpiredPendingAsync(
        DateTime utcNow,
        int batchSize,
        CancellationToken ct = default);

    /// <summary>Atomically transitions a single pending, expired order to <see cref="OrderStatus.Cancelled"/>.</summary>
    /// <param name="orderId">The order to cancel.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the order was pending and got cancelled.</returns>
    Task<bool> TryCancelIfExpiredAsync(OrderId orderId, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Atomically transitions a single pending, non-expired order to <see cref="OrderStatus.Paid"/>.</summary>
    /// <param name="orderId">The order being paid.</param>
    /// <param name="utcNow">The UTC time the payment settled.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the order was pending and got marked paid.</returns>
    Task<bool> TryMarkPaidAsync(OrderId orderId, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Atomically transitions a single pending order to <see cref="OrderStatus.Failed"/>.</summary>
    /// <param name="orderId">The order whose payment failed.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the order was pending and got marked failed.</returns>
    Task<bool> TryMarkFailedAsync(OrderId orderId, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Stages a new order and its lines; persisted on SaveAsync.</summary>
    /// <param name="order">The order to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(OrderEntity order, CancellationToken ct = default);
}

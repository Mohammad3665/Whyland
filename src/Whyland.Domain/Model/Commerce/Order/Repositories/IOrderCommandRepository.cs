using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Domain.Model.Commerce.Order.Repositories;

/// <summary>
/// Command-side repository for the <c>Order</c> aggregate (s9.5).
/// </summary>
/// <remarks>
/// Persistence happens through <c>IUnitOfWork.SaveAsync()</c>; this interface never saves on its own,
/// so the order, its lines, its payment and the coupon reservation can be committed together (s9.4.12).
/// </remarks>
public interface IOrderCommandRepository
{
    /// <summary>Returns the tracked order with its lines, or null when it does not exist.</summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<OrderEntity?> GetByIdAsync(OrderId id, CancellationToken ct = default);

    /// <summary>Returns the account's pending order, with its lines, newest first; null when none exists.</summary>
    /// <param name="userId">The account that placed it.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<OrderEntity?> GetPendingByUserAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Stages a new order and its lines; persisted on SaveAsync.</summary>
    /// <param name="order">The order to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(OrderEntity order, CancellationToken ct = default);
}

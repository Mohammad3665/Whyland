using PaymentEntity = Whyland.Domain.Model.Commerce.Payment.Entities.Payment;

namespace Whyland.Domain.Model.Commerce.Payment.Repositories;

/// <summary>
/// Command-side repository for the <c>Payment</c> aggregate (s9.9).
/// </summary>
public interface IPaymentCommandRepository
{
    /// <summary>
    /// Returns the tracked payment that carries the given gateway handle, with its order and the order's
    /// lines, or null when no attempt has that handle.
    /// </summary>
    /// <param name="authority">The gateway handle the callback arrived with.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<PaymentEntity?> GetByAuthorityAsync(string authority, CancellationToken ct = default);

    /// <summary>Returns the order's latest attempt, or null when none was opened.</summary>
    /// <param name="orderId">The order whose attempt is read.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<PaymentEntity?> GetLatestForOrderAsync(OrderId orderId, CancellationToken ct = default);

    /// <summary>
    /// Atomically cancels every still-pending payment attempt belonging to <paramref name="orderId"/>,
    /// used when the parent pending order expires (s9.6.1).
    /// </summary>
    /// <param name="orderId">The expired order identifier.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<int> CancelPendingByOrderAsync(OrderId orderId, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Stages a new payment attempt; persisted on SaveAsync.</summary>
    /// <param name="payment">The attempt to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(PaymentEntity payment, CancellationToken ct = default);
}

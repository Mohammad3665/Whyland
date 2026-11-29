using Whyland.Domain.Model.Commerce.Order.Errors;
using Whyland.Domain.Model.Commerce.Order.ValueObjects;
using Whyland.Shared.Results;
using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;
using OrderItemEntity = Whyland.Domain.Model.Commerce.OrderItem.Entities.OrderItem;
using PaymentEntity = Whyland.Domain.Model.Commerce.Payment.Entities.Payment;

namespace Whyland.Domain.Model.Commerce.Order.Entities;

/// <summary>
/// A payable order of one or more courses, created by the purchasing user (s5.5).
/// Money fields are snapshots; per-course prices are held by <see cref="OrderItemEntity"/>.
/// </summary>
/// <remarks>
/// <para>
/// The server computes every amount: the order is built from the effective prices of the cart lines
/// and the coupon discount it is handed, and it never accepts a total from the browser (s9.5.3,
/// s9.7). Once created, the money on it is frozen; later price, discount or coupon changes do not
/// touch it.
/// </para>
/// <para>
/// The status moves only through <see cref="MarkPaid"/>, <see cref="MarkFailed"/> and
/// <see cref="Cancel"/>, each of which refuses a state it cannot come from. That is what makes a
/// replayed payment callback harmless (s9.6, s9.10).
/// </para>
/// </remarks>
public class Order : BaseEntity<OrderId>, ISoftDeletable
{
    #region Properties

    /// <summary>
    /// The user who placed the order (s5.5).
    /// </summary>
    public UserId UserId { get; private set; }

    /// <summary>
    /// Total payable amount of the order, after any coupon discount.
    /// </summary>
    public decimal TotalAmount { get; private set; }

    /// <summary>
    /// The current state of the order in the purchase flow.
    /// </summary>
    public OrderStatus Status { get; private set; }

    /// <summary>
    /// UTC time at which the order was fully paid; null until payment succeeds.
    /// </summary>
    public DateTime? PaidAt { get; private set; }

    /// <summary>
    /// UTC time after which a still-pending order expires and payments are refused.
    /// </summary>
    public DateTime? ExpiresAt { get; private set; }

    /// <summary>
    /// The coupon applied to this order; null when no coupon was used (s5.6).
    /// </summary>
    public CouponId? CouponId { get; private set; }

    /// <summary>
    /// The amount actually discounted by the coupon at purchase time; 0 without a coupon.
    /// </summary>
    public decimal CouponDiscountAmount { get; private set; }

    /// <summary>
    /// The identifier of the user who performed the soft-delete operation.
    /// </summary>
    public UserId? DeletedBy { get; private set; }

    /// <summary>
    /// Indicates whether the entity has been soft-deleted and must be excluded from ordinary queries.
    /// </summary>
    public bool IsDeleted { get; private set; }

    /// <summary>
    /// The UTC time at which the entity was soft-deleted.
    /// </summary>
    public DateTime? DeletedAt { get; private set; }

    /// <summary>Whether the order is still waiting for its payment.</summary>
    public bool IsPending => Status is OrderStatus.Pending;

    /// <summary>Whether the order can still be paid: pending and inside its window (s9.6.1).</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public bool IsPayable(DateTime utcNow) =>
        IsPending && (ExpiresAt is null || ExpiresAt > utcNow);

    #endregion

    #region Relations

    /// <summary>
    /// The purchasing user.
    /// </summary>
    public User User { get; private set; } = null!;

    /// <summary>
    /// The applied coupon, when any.
    /// </summary>
    public CouponEntity? Coupon { get; private set; }

    /// <summary>
    /// The individual course lines of this order.
    /// </summary>
    public ICollection<OrderItemEntity> OrderItems { get; } = [];

    /// <summary>
    /// All payment attempts made against this order.
    /// </summary>
    public ICollection<PaymentEntity> Payments { get; } = [];

    #endregion

    #region Construction

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// Not intended for direct use — create orders through <see cref="Create"/>.
    /// </summary>
    private Order() { }

    /// <summary>
    /// Creates a pending order from the priced cart lines and the coupon discount the server already
    /// validated (s9.5.1, s9.5.3).
    /// </summary>
    /// <param name="userId">The account buying the courses.</param>
    /// <param name="lines">The priced lines; at least one, each with a non-negative effective price.</param>
    /// <param name="couponId">The coupon that was applied, when one was.</param>
    /// <param name="couponDiscountAmount">The discount the coupon took off; 0 without a coupon.</param>
    /// <param name="utcNow">The current UTC time, the start of the pending window.</param>
    /// <param name="expiresAt">The end of the pending window (s9.6.1).</param>
    /// <returns>
    /// A successful <see cref="Result{T}"/> containing the new order,
    /// or a failure describing the first violated invariant.
    /// </returns>
    public static Result<Order> Create(
        UserId userId,
        IReadOnlyList<OrderLine> lines,
        CouponId? couponId,
        decimal couponDiscountAmount,
        DateTime utcNow,
        DateTime expiresAt)
    {
        if (lines is null || lines.Count == 0)
            return OrderErrors.Empty();

        if (expiresAt <= utcNow)
            return OrderErrors.InvalidExpiration();

        if (couponDiscountAmount < 0m)
            return OrderErrors.InvalidAmount();

        // Quantity and price are refused separately: a negative price is a pricing bug, an impossible
        // quantity is a request that never described a purchase.
        if (lines.FirstOrDefault(x => x.Quantity <= 0) is { } impossibleQuantity)
            return OrderErrors.InvalidQuantity(impossibleQuantity.CourseId);

        if (lines.Any(x => x.UnitPrice < 0m))
            return OrderErrors.InvalidAmount();

        var subtotal = lines.Sum(x => x.UnitPrice * x.Quantity);

        // A coupon can only take off money that is actually there, and a zero-amount order is not
        // supported in this version (s9.4.10).
        if (couponDiscountAmount > subtotal)
            return OrderErrors.InvalidAmount();

        var total = subtotal - couponDiscountAmount;

        if (total <= 0m)
            return OrderErrors.InvalidAmount();

        var order = new Order
        {
            Id = OrderId.From(Guid.NewGuid()),
            UserId = userId,
            TotalAmount = total,
            Status = OrderStatus.Pending,
            CouponId = couponId,
            CouponDiscountAmount = couponDiscountAmount,
            ExpiresAt = expiresAt,
        };

        foreach (var line in lines)
            order.OrderItems.Add(OrderItemEntity.Create(order.Id, line.CourseId, line.UnitPrice, line.Quantity));

        return order;
    }

    #endregion

    #region Behaviour

    /// <summary>
    /// Marks the order as paid: the gateway confirmed the money at <paramref name="utcNow"/>.
    /// </summary>
    /// <remarks>
    /// The caller is expected to have verified the payment with the gateway first; a client that merely
    /// reports success must never reach this method (s9.6).
    /// </remarks>
    /// <param name="utcNow">The UTC time the confirmed payment happened.</param>
    /// <returns>A successful <see cref="Result"/>, or the reason the transition was refused.</returns>
    public Result MarkPaid(DateTime utcNow)
    {
        if (Status is OrderStatus.Paid)
            return OrderErrors.AlreadyPaid();

        if (Status is not OrderStatus.Pending)
            return OrderErrors.InvalidTransition(Status);

        // A payment that arrives after the window closed is not silently accepted: the caller records it
        // and reports it instead of granting access (s9.6.1).
        if (ExpiresAt is { } expiresAt && expiresAt <= utcNow)
            return OrderErrors.InvalidTransition(Status);

        Status = OrderStatus.Paid;
        PaidAt = utcNow;

        return Result.Success();
    }

    /// <summary>Marks a pending order as failed, after the gateway refused the payment.</summary>
    /// <returns>A successful <see cref="Result"/>, or the reason the transition was refused.</returns>
    public Result MarkFailed() => MoveTo(OrderStatus.Failed);

    /// <summary>
    /// Cancels a pending order, as the expiration job does when its window closed (s9.6.1).
    /// </summary>
    /// <returns>A successful <see cref="Result"/>, or the reason the transition was refused.</returns>
    public Result Cancel() => MoveTo(OrderStatus.Cancelled);

    /// <summary>
    /// Cancels the order when its pending window has passed; an order in any other state is left alone,
    /// which is what makes a repeated sweep idempotent (s9.6.1).
    /// </summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>True when this call moved the order to cancelled.</returns>
    public bool CancelIfExpired(DateTime utcNow)
    {
        if (Status is not OrderStatus.Pending)
            return false;

        if (ExpiresAt is not { } expiresAt || expiresAt > utcNow)
            return false;

        Status = OrderStatus.Cancelled;
        return true;
    }

    /// <summary>Whether the pending window has closed while the order is still unpaid.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public bool IsExpired(DateTime utcNow) =>
        IsPending && ExpiresAt is { } expiresAt && expiresAt <= utcNow;

    /// <summary>Moves a pending order to a terminal unpaid state.</summary>
    /// <param name="target">The state to move to; only failed and cancelled are accepted.</param>
    private Result MoveTo(OrderStatus target)
    {
        if (Status is not OrderStatus.Pending)
            return OrderErrors.InvalidTransition(Status);

        Status = target;
        return Result.Success();
    }

    #endregion
}

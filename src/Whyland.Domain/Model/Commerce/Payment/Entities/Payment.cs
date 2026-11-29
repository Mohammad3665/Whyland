using Whyland.Domain.Model.Commerce.Payment.Errors;
using Whyland.Shared.Results;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Domain.Model.Commerce.Payment.Entities;

/// <summary>
/// A single payment attempt against an <see cref="OrderEntity"/>, tracked via the gateway (s5.7).
/// </summary>
/// <remarks>
/// <para>
/// The row is created as <see cref="PaymentStatus.Pending"/> when the order is created, carries the
/// amount that must equal the order's payable amount (s9.9), and is settled exactly once by the
/// gateway callback. Every transition refuses any state it cannot come from, so a callback that
/// arrives twice cannot settle the same payment twice (s9.10).
/// </para>
/// <para>
/// <see cref="Authority"/> is the gateway's own handle for this attempt and is what the callback is
/// resolved by; <see cref="TrackingNumber"/> is the reference the gateway returns only after it has
/// taken the money.
/// </para>
/// </remarks>
public class Payment : BaseEntity<PaymentId>
{
    #region Limits

    // Every column length is declared once on the entity that owns the column, so the
    // EF mapping, the request validators and the domain rules all read the same number.
    // Changing a size means editing one line here.

    /// <summary>Maximum allowed length of <see cref="TrackingNumber"/>; also the database column size.</summary>
    public const int MaxTrackingNumberLength = 100;

    /// <summary>Maximum allowed length of <see cref="Authority"/>; also the database column size.</summary>
    public const int MaxAuthorityLength = 100;

    #endregion

    #region Properties

    /// <summary>
    /// The order being paid.
    /// </summary>
    public OrderId OrderId { get; private set; }

    /// <summary>
    /// The payment channel used (e.g. online gateway).
    /// </summary>
    public PaymentMethod PaymentMethod { get; private set; }

    /// <summary>
    /// Amount of this payment attempt.
    /// </summary>
    public decimal Amount { get; private set; }

    /// <summary>
    /// The outcome of the payment attempt.
    /// </summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>
    /// The gateway's handle for this attempt, used to resolve the callback; null until the gateway
    /// accepts the request.
    /// </summary>
    public string? Authority { get; private set; }

    /// <summary>
    /// Unique reference returned by the payment gateway; null until the bank responds (s5.7).
    /// </summary>
    public string? TrackingNumber { get; private set; }

    /// <summary>
    /// UTC time at which payment succeeded; null until then.
    /// </summary>
    public DateTime? PaidAt { get; private set; }

    /// <summary>Whether the gateway has not answered for this attempt yet.</summary>
    public bool IsPending => Status is PaymentStatus.Pending;

    #endregion

    #region Relations

    /// <summary>
    /// The parent order.
    /// </summary>
    public OrderEntity Order { get; private set; } = null!;

    #endregion

    #region Construction

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// </summary>
    private Payment() { }

    /// <summary>
    /// Opens a pending attempt for the order's payable amount (s9.9).
    /// </summary>
    /// <param name="orderId">The order being paid.</param>
    /// <param name="paymentMethod">The channel the customer chose.</param>
    /// <param name="amount">The amount to authorise; must match the order's payable amount.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the attempt, or the reason it was refused.</returns>
    public static Result<Payment> Create(OrderId orderId, PaymentMethod paymentMethod, decimal amount)
    {
        if (!Enum.IsDefined(paymentMethod))
            return PaymentErrors.InvalidAmount();

        if (amount <= 0m)
            return PaymentErrors.InvalidAmount();

        return new Payment
        {
            Id = PaymentId.From(Guid.NewGuid()),
            OrderId = orderId,
            PaymentMethod = paymentMethod,
            Amount = amount,
            Status = PaymentStatus.Pending,
        };
    }

    #endregion

    #region Behaviour

    /// <summary>
    /// Stores the handle the gateway returned for this attempt, so the callback can find this row.
    /// </summary>
    /// <param name="authority">The gateway handle.</param>
    /// <returns>A successful <see cref="Result"/>, or the reason it was refused.</returns>
    public Result AttachAuthority(string authority)
    {
        var trimmed = authority?.Trim();

        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > MaxAuthorityLength)
            return PaymentErrors.InvalidGatewayReference(nameof(Authority));

        if (Status is not PaymentStatus.Pending)
            return PaymentErrors.InvalidTransition(Status);

        Authority = trimmed;
        return Result.Success();
    }

    /// <summary>
    /// Settles the attempt after the gateway confirmed the money and returned its reference (s9.9).
    /// </summary>
    /// <param name="trackingNumber">The gateway reference for the completed payment.</param>
    /// <param name="utcNow">The UTC time of the confirmation.</param>
    /// <returns>A successful <see cref="Result"/>, or the reason it was refused.</returns>
    public Result MarkSuccessful(string trackingNumber, DateTime utcNow)
    {
        var trimmed = trackingNumber?.Trim();

        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > MaxTrackingNumberLength)
            return PaymentErrors.InvalidGatewayReference(nameof(TrackingNumber));

        if (Status is not PaymentStatus.Pending)
            return PaymentErrors.InvalidTransition(Status);

        Status = PaymentStatus.Successful;
        TrackingNumber = trimmed;
        PaidAt = utcNow;

        return Result.Success();
    }

    /// <summary>Marks the attempt as failed, after the gateway refused it or the customer abandoned it.</summary>
    /// <returns>A successful <see cref="Result"/>, or the reason it was refused.</returns>
    public Result MarkFailed() => MoveTo(PaymentStatus.Failed);

    /// <summary>Cancels a pending attempt, as the pending-order expiration does (s9.6.1).</summary>
    /// <returns>A successful <see cref="Result"/>, or the reason it was refused.</returns>
    public Result Cancel() => MoveTo(PaymentStatus.Cancelled);

    /// <summary>Moves a pending attempt to a terminal unpaid state.</summary>
    /// <param name="target">The state to move to.</param>
    private Result MoveTo(PaymentStatus target)
    {
        if (Status is not PaymentStatus.Pending)
            return PaymentErrors.InvalidTransition(Status);

        Status = target;
        return Result.Success();
    }

    #endregion
}

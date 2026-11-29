namespace Whyland.Shared.Dtos.Commerce.Admin.Orders;

/// <summary>
/// One row of the admin order table: who bought, what it cost, the coupon that was applied and how the
/// order ended, plus the latest payment attempt so the row can say «در انتظار پرداخت» honestly.
/// </summary>
/// <param name="Id">The order identifier, shown as the order number.</param>
/// <param name="CustomerName">Full name of the purchasing account, or null when the row has none.</param>
/// <param name="TotalAmount">The payable amount that was charged or is awaited.</param>
/// <param name="CouponCode">The coupon that was applied, or null when none was.</param>
/// <param name="CouponDiscountAmount">The discount that coupon took off; 0 without a coupon.</param>
/// <param name="Status">Stored numeric value of <c>OrderStatus</c>.</param>
/// <param name="CreatedAt">UTC time the order was placed.</param>
/// <param name="PaidAt">UTC time the order was paid; null until then.</param>
/// <param name="ExpiresAt">UTC end of the pending window, for an order that is still waiting.</param>
/// <param name="PaymentMethod">Stored numeric value of the latest attempt's gateway, or null.</param>
/// <param name="PaymentStatus">Stored numeric value of the latest attempt's state, or null.</param>
/// <param name="TrackingNumber">The gateway reference of the latest attempt, when it succeeded.</param>
public sealed record AdminOrderListItemDto(
    Guid Id,
    string? CustomerName,
    decimal TotalAmount,
    string? CouponCode,
    decimal CouponDiscountAmount,
    int Status,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? ExpiresAt,
    int? PaymentMethod,
    int? PaymentStatus,
    string? TrackingNumber);

namespace Whyland.Shared.Dtos.Commerce.Admin.Orders;

/// <summary>
/// The order-details modal: the order header, the customer it was stamped with, the latest payment
/// attempt and the purchased lines with their price snapshots.
/// </summary>
/// <param name="Id">The order identifier, shown as the order number.</param>
/// <param name="CustomerName">Full name of the purchasing account, or null when the row has none.</param>
/// <param name="CustomerPhone">The phone on the account at read time, when present.</param>
/// <param name="CustomerEmail">The e-mail on the account at read time, when present.</param>
/// <param name="Status">Stored numeric value of <c>OrderStatus</c>.</param>
/// <param name="TotalAmount">The payable amount of the order.</param>
/// <param name="CouponCode">The coupon that was applied, or null when none was.</param>
/// <param name="CouponDiscountAmount">The discount that coupon took off.</param>
/// <param name="CreatedAt">UTC time the order was placed.</param>
/// <param name="PaidAt">UTC time the order was paid; null until then.</param>
/// <param name="ExpiresAt">UTC end of the pending window, for an order that is still waiting.</param>
/// <param name="PaymentMethod">Stored numeric value of the latest attempt's gateway, or null.</param>
/// <param name="PaymentStatus">Stored numeric value of the latest attempt's state, or null.</param>
/// <param name="PaymentAmount">Amount of the latest attempt, or null when none was opened.</param>
/// <param name="TrackingNumber">The gateway reference of the latest attempt, when it succeeded.</param>
/// <param name="Items">The purchased lines, oldest first.</param>
public sealed record AdminOrderDetailsDto(
    Guid Id,
    string? CustomerName,
    string? CustomerPhone,
    string? CustomerEmail,
    int Status,
    decimal TotalAmount,
    string? CouponCode,
    decimal CouponDiscountAmount,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? ExpiresAt,
    int? PaymentMethod,
    int? PaymentStatus,
    decimal? PaymentAmount,
    string? TrackingNumber,
    IReadOnlyList<AdminOrderItemDto> Items);

/// <summary>One purchased line of an order, with the price it was bought at.</summary>
/// <param name="CourseId">The purchased course.</param>
/// <param name="Name">Course name as the catalogue shows it now.</param>
/// <param name="Quantity">Seats on the line.</param>
/// <param name="UnitPrice">Price of one seat at purchase time.</param>
/// <param name="TotalPrice">Line total.</param>
public sealed record AdminOrderItemDto(
    long CourseId,
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice);

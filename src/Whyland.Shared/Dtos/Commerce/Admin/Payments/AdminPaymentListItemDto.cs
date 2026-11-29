namespace Whyland.Shared.Dtos.Commerce.Admin.Payments;

/// <summary>
/// One row of the admin payment table: the attempt itself, plus enough of its order to read the row
/// without a second request.
/// </summary>
/// <param name="Id">The payment attempt identifier.</param>
/// <param name="OrderId">The order being paid.</param>
/// <param name="CustomerName">Full name of the purchasing account, or null when the row has none.</param>
/// <param name="PaymentMethod">Stored numeric value of <c>PaymentMethod</c>.</param>
/// <param name="Amount">Amount of this attempt.</param>
/// <param name="Status">Stored numeric value of <c>PaymentStatus</c>.</param>
/// <param name="TrackingNumber">The gateway reference, when the attempt succeeded.</param>
/// <param name="CreatedAt">UTC time the attempt was opened.</param>
/// <param name="PaidAt">UTC time the attempt was settled; null until then.</param>
/// <param name="OrderStatus">Stored numeric value of the order's state.</param>
/// <param name="OrderTotalAmount">The payable amount of the order.</param>
/// <param name="OrderCreatedAt">UTC time the order was placed.</param>
public sealed record AdminPaymentListItemDto(
    Guid Id,
    Guid OrderId,
    string? CustomerName,
    int PaymentMethod,
    decimal Amount,
    int Status,
    string? TrackingNumber,
    DateTime CreatedAt,
    DateTime? PaidAt,
    int OrderStatus,
    decimal OrderTotalAmount,
    DateTime OrderCreatedAt);

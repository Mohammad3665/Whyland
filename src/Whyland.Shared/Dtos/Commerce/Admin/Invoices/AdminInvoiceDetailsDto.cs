namespace Whyland.Shared.Dtos.Commerce.Admin.Invoices;

/// <summary>
/// The invoice-details modal: the frozen customer, money and gateway snapshots of one invoice, plus
/// the lines it was issued for.
/// </summary>
/// <param name="Id">The invoice identifier.</param>
/// <param name="InvoiceNumber">The unique, human-readable invoice number.</param>
/// <param name="InvoiceDate">UTC time the invoice was issued.</param>
/// <param name="OrderId">The order the invoice was issued for.</param>
/// <param name="PaymentMethod">Stored numeric value of the gateway, when the invoice has a payment.</param>
/// <param name="TrackingNumber">Reference the gateway returned, when it returned one.</param>
/// <param name="CustomerName">Name the invoice was issued to, when it was stored.</param>
/// <param name="CustomerPhone">Phone the invoice was issued to, when it was stored.</param>
/// <param name="CustomerEmail">E-mail the invoice was issued to, when it was stored.</param>
/// <param name="Subtotal">Sum of the line totals before every discount.</param>
/// <param name="Discount">Total discount applied, including the coupon discount.</param>
/// <param name="CouponCode">Coupon that was applied, when one was.</param>
/// <param name="CouponDiscount">Amount the coupon took off.</param>
/// <param name="Tax">Tax added to the total.</param>
/// <param name="FinalAmount">Amount payable on the invoice.</param>
/// <param name="PaymentStatus">Stored numeric value of <c>PaymentStatus</c>.</param>
/// <param name="Items">The lines the invoice was issued for, oldest first.</param>
public sealed record AdminInvoiceDetailsDto(
    Guid Id,
    string InvoiceNumber,
    DateTime InvoiceDate,
    Guid OrderId,
    int? PaymentMethod,
    string? TrackingNumber,
    string? CustomerName,
    string? CustomerPhone,
    string? CustomerEmail,
    decimal Subtotal,
    decimal Discount,
    string? CouponCode,
    decimal CouponDiscount,
    decimal Tax,
    decimal FinalAmount,
    int PaymentStatus,
    IReadOnlyList<AdminInvoiceLineDto> Items);

/// <summary>One invoiced line with the price it was frozen at.</summary>
/// <param name="ProductName">Course name at issue time.</param>
/// <param name="Quantity">Seats invoiced on the line.</param>
/// <param name="UnitPrice">Price of one seat at issue time.</param>
/// <param name="Discount">Discount applied to the line.</param>
/// <param name="TotalPrice">Line total after its discount.</param>
public sealed record AdminInvoiceLineDto(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal TotalPrice);

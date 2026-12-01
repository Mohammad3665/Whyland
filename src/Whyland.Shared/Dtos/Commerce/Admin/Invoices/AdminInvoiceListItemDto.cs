namespace Whyland.Shared.Dtos.Commerce.Admin.Invoices;

/// <summary>
/// One row of the admin invoice table: the issued snapshot itself, plus the order it documents.
/// </summary>
/// <param name="Id">The invoice identifier.</param>
/// <param name="InvoiceNumber">The unique, human-readable invoice number.</param>
/// <param name="InvoiceDate">UTC time the invoice was issued.</param>
/// <param name="OrderId">The order the invoice was issued for.</param>
/// <param name="CustomerName">Name the invoice was issued to, when it was stored.</param>
/// <param name="CustomerPhone">Phone the invoice was issued to, when it was stored.</param>
/// <param name="Subtotal">Sum of the line totals before every discount.</param>
/// <param name="Discount">Total discount applied, including the coupon discount.</param>
/// <param name="FinalAmount">Amount payable on the invoice.</param>
/// <param name="PaymentStatus">Stored numeric value of <c>PaymentStatus</c>.</param>
/// <param name="ItemCount">How many course lines the invoice carries.</param>
public sealed record AdminInvoiceListItemDto(
    Guid Id,
    string InvoiceNumber,
    DateTime InvoiceDate,
    Guid OrderId,
    string? CustomerName,
    string? CustomerPhone,
    decimal Subtotal,
    decimal Discount,
    decimal FinalAmount,
    int PaymentStatus,
    int ItemCount);

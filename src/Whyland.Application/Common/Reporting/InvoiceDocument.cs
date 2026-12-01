namespace Whyland.Application.Common.Reporting;

/// <summary>
/// The financial snapshot of one invoice, shaped for a renderer rather than for a page (s10.4).
/// </summary>
/// <remarks>
/// Every value here comes from the invoice row itself, never from the current course, user or coupon,
/// so printing an old invoice cannot show today's prices (s10.3). The document carries raw numbers
/// and dates: turning them into Persian digits, tomans and a Jalali date is the renderer's job, and
/// the domain layer never sees a PDF library (s10.4.4).
/// </remarks>
/// <param name="InvoiceNumber">The unique, human-readable invoice number.</param>
/// <param name="InvoiceDate">UTC time the invoice was issued.</param>
/// <param name="CustomerName">Customer name at issue time, when it was stored.</param>
/// <param name="CustomerPhone">Customer phone at issue time, when it was stored.</param>
/// <param name="CustomerEmail">Customer e-mail at issue time, when it was stored.</param>
/// <param name="OrderId">The order the invoice was issued for.</param>
/// <param name="PaymentMethod">Stored gateway of the payment, when the invoice has one.</param>
/// <param name="TrackingNumber">Reference the gateway returned, when it returned one.</param>
/// <param name="Subtotal">Sum of the line totals before every discount.</param>
/// <param name="Discount">Total discount applied, including the coupon discount.</param>
/// <param name="CouponCode">Coupon code that was used, when one was.</param>
/// <param name="CouponDiscount">Amount the coupon took off.</param>
/// <param name="Tax">Tax added to the total.</param>
/// <param name="FinalAmount">Amount payable on the invoice.</param>
/// <param name="PaymentStatus">Stored payment state the invoice reflects.</param>
/// <param name="Items">The lines the invoice was issued for.</param>
/// <param name="BrandName">Configured site/brand display name shown in the invoice header and footer.</param>
public sealed record InvoiceDocument(
    string InvoiceNumber,
    DateTime InvoiceDate,
    string? CustomerName,
    string? CustomerPhone,
    string? CustomerEmail,
    Guid OrderId,
    int? PaymentMethod,
    string? TrackingNumber,
    decimal Subtotal,
    decimal Discount,
    string? CouponCode,
    decimal CouponDiscount,
    decimal Tax,
    decimal FinalAmount,
    int PaymentStatus,
    IReadOnlyList<InvoiceDocumentLine> Items,
    string BrandName = Whyland.Shared.Dtos.Settings.SiteSettingsSnapshotDto.DefaultSiteTitle)
{
    /// <summary>
    /// Builds the document from the invoice row the profile query returned. Nothing is recalculated:
    /// the totals are the stored snapshot, so the PDF and the page cannot disagree.
    /// </summary>
    /// <param name="invoice">The invoice with its lines.</param>
    /// <param name="brandName">Configured brand title from <c>SiteSettings</c>.</param>
    public static InvoiceDocument From(
        ProfileInvoiceDetailsDto invoice,
        string? brandName = null) => new(
        invoice.InvoiceNumber,
        invoice.InvoiceDate,
        invoice.CustomerName,
        invoice.CustomerPhone,
        invoice.CustomerEmail,
        invoice.OrderId,
        invoice.PaymentMethod,
        invoice.TrackingNumber,
        invoice.Subtotal,
        invoice.Discount,
        invoice.CouponCode,
        invoice.CouponDiscount,
        invoice.Tax,
        invoice.FinalAmount,
        invoice.PaymentStatus,
        invoice.Items
            .Select(x => new InvoiceDocumentLine(
                x.ProductName,
                x.Quantity,
                x.UnitPrice,
                x.Discount,
                x.TotalPrice))
            .ToList(),
        string.IsNullOrWhiteSpace(brandName)
            ? Whyland.Shared.Dtos.Settings.SiteSettingsSnapshotDto.DefaultSiteTitle
            : brandName.Trim());

    /// <summary>
    /// Builds the document from the invoice row the admin query returned, for the panel's download
    /// and print buttons. Nothing is recalculated: the totals are the stored snapshot, so the PDF of
    /// an old invoice never shows today's prices (s10.3).
    /// </summary>
    /// <param name="invoice">The invoice with its lines.</param>
    /// <param name="brandName">Configured brand title from <c>SiteSettings</c>.</param>
    public static InvoiceDocument From(
        AdminInvoiceDetailsDto invoice,
        string? brandName = null) => new(
        invoice.InvoiceNumber,
        invoice.InvoiceDate,
        invoice.CustomerName,
        invoice.CustomerPhone,
        invoice.CustomerEmail,
        invoice.OrderId,
        invoice.PaymentMethod,
        invoice.TrackingNumber,
        invoice.Subtotal,
        invoice.Discount,
        invoice.CouponCode,
        invoice.CouponDiscount,
        invoice.Tax,
        invoice.FinalAmount,
        invoice.PaymentStatus,
        invoice.Items
            .Select(x => new InvoiceDocumentLine(
                x.ProductName,
                x.Quantity,
                x.UnitPrice,
                x.Discount,
                x.TotalPrice))
            .ToList(),
        string.IsNullOrWhiteSpace(brandName)
            ? Whyland.Shared.Dtos.Settings.SiteSettingsSnapshotDto.DefaultSiteTitle
            : brandName.Trim());
}

/// <summary>One priced line of the invoice document (s10.2).</summary>
/// <param name="ProductName">Course name at issue time.</param>
/// <param name="Quantity">Seats invoiced on the line.</param>
/// <param name="UnitPrice">Price of one seat at issue time.</param>
/// <param name="Discount">Discount applied to the line.</param>
/// <param name="TotalPrice">Line total after its discount.</param>
public sealed record InvoiceDocumentLine(
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Discount,
    decimal TotalPrice);

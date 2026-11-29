
using Whyland.Domain.Model.Commerce.Invoice.Errors;
using Whyland.Domain.Model.Commerce.Invoice.ValueObjects;
using Whyland.Shared.Results;
using InvoiceItemEntity = Whyland.Domain.Model.Commerce.InvoiceItem.Entities.InvoiceItem;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;

namespace Whyland.Domain.Model.Commerce.Invoice.Entities;

/// <summary>
/// A printable purchase invoice holding immutable snapshots of customer, money and coupon data (s5.8).
/// Properties are deliberately settable only by the entity itself so snapshots stay unmodifiable.
/// </summary>
public class Invoice : BaseEntity<InvoiceId>, ISoftDeletable
{
    #region Limits

    // Every column length is declared once on the entity that owns the column, so the
    // EF mapping, the request validators and the domain rules all read the same number.
    // Changing a size means editing one line here.

    /// <summary>Maximum allowed length of <see cref="CouponCode"/>; also the database column size.</summary>
    public const int MaxCouponCodeLength = 50;

    /// <summary>Maximum allowed length of <see cref="CustomerEmail"/>; also the database column size.</summary>
    public const int MaxCustomerEmailLength = 256;

    /// <summary>Maximum allowed length of <see cref="CustomerName"/>; also the database column size.</summary>
    public const int MaxCustomerNameLength = 200;

    /// <summary>Maximum allowed length of <see cref="CustomerPhone"/>; also the database column size.</summary>
    public const int MaxCustomerPhoneLength = 20;

    /// <summary>Maximum allowed length of <see cref="InvoiceNumber"/>; also the database column size.</summary>
    public const int MaxInvoiceNumberLength = 50;

    #endregion

    #region Properties

    /// <summary>
    /// The system-wide unique, human-readable invoice number.
    /// </summary>
    public string InvoiceNumber { get; private set; } = string.Empty;

    /// <summary>
    /// UTC date the invoice was generated.
    /// </summary>
    public DateTime InvoiceDate { get; private set; }

    /// <summary>
    /// The order the invoice was issued for.
    /// </summary>
    public OrderId OrderId { get; private set; }

    /// <summary>
    /// The successful payment that triggered the invoice.
    /// </summary>
    public PaymentId PaymentId { get; private set; }

    /// <summary>
    /// The customer the invoice was issued to.
    /// </summary>
    public UserId UserId { get; private set; }

    /// <summary>
    /// Snapshot of the customer's full name at issue time.
    /// </summary>
    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>
    /// Snapshot of the customer's phone number at issue time.
    /// </summary>
    public string CustomerPhone { get; private set; } = string.Empty;

    /// <summary>
    /// Snapshot of the customer's email at issue time.
    /// </summary>
    public string CustomerEmail { get; private set; } = string.Empty;

    /// <summary>
    /// Sum of line totals before any discounts.
    /// </summary>
    public decimal Subtotal { get; private set; }

    /// <summary>
    /// Total discount applied, including the coupon discount.
    /// </summary>
    public decimal Discount { get; private set; }

    /// <summary>
    /// Snapshot of the coupon code; null when no coupon was used.
    /// </summary>
    public string? CouponCode { get; private set; }

    /// <summary>
    /// Snapshot of the coupon discount; 0 when no coupon was used.
    /// </summary>
    public decimal CouponDiscount { get; private set; }

    /// <summary>
    /// Tax amount applied to the invoice.
    /// </summary>
    public decimal Tax { get; private set; }

    /// <summary>
    /// Final payable amount after discounts and tax.
    /// </summary>
    public decimal FinalAmount { get; private set; }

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

    /// <summary>
    /// The payment status reflected by the invoice (Paid, Refunded, ...).
    /// </summary>
    public PaymentStatus PaymentStatus { get; private set; }

    #endregion

    #region Relations

    private readonly List<InvoiceItemEntity> _items = new();

    /// <summary>
    /// The immutable line items of the invoice.
    /// </summary>
    public IReadOnlyCollection<InvoiceItemEntity> Items => _items.AsReadOnly();

    /// <summary>
    /// The parent order.
    /// </summary>
    public OrderEntity Order { get; private set; } = null!;

    /// <summary>
    /// The invoiced customer.
    /// </summary>
    public User User { get; private set; } = null!;

    #endregion

    #region Construction

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// Not intended for direct use — issue invoices through <see cref="Issue"/>.
    /// </summary>
    private Invoice() { }

    /// <summary>
    /// Issues the invoice for a confirmed payment, freezing the customer, money and coupon values it
    /// is given (s10.1, s10.2).
    /// </summary>
    /// <remarks>
    /// Everything is a snapshot: the handler resolves the name, phone and e-mail once, and no later
    /// change to the account, the course or the coupon can rewrite them (s10.3). The totals are derived
    /// here from the lines so a caller cannot pass a final amount that disagrees with them.
    /// </remarks>
    /// <param name="orderId">The settled order.</param>
    /// <param name="paymentId">The payment that confirmed it.</param>
    /// <param name="userId">The invoiced customer.</param>
    /// <param name="invoiceNumber">The unique, human-readable invoice number.</param>
    /// <param name="customerName">Customer name at issue time.</param>
    /// <param name="customerPhone">Customer phone at issue time.</param>
    /// <param name="customerEmail">Customer e-mail at issue time.</param>
    /// <param name="lines">The priced lines; at least one.</param>
    /// <param name="couponCode">The coupon code that was used, when one was.</param>
    /// <param name="couponDiscount">The coupon discount that was applied; 0 without a coupon.</param>
    /// <param name="tax">Tax applied to the invoice; 0 in this version.</param>
    /// <param name="issuedAtUtc">The UTC time of issue.</param>
    /// <returns>A successful <see cref="Result{T}"/> containing the invoice, or the reason it was refused.</returns>
    public static Result<Invoice> Issue(
        OrderId orderId,
        PaymentId paymentId,
        UserId userId,
        string invoiceNumber,
        string customerName,
        string customerPhone,
        string customerEmail,
        IReadOnlyList<InvoiceLine> lines,
        string? couponCode,
        decimal couponDiscount,
        decimal tax,
        DateTime issuedAtUtc)
    {
        if (lines is null || lines.Count == 0)
            return InvoiceErrors.Empty();

        var trimmedNumber = invoiceNumber?.Trim();
        var trimmedName = customerName?.Trim();

        if (string.IsNullOrWhiteSpace(trimmedNumber) || trimmedNumber.Length > MaxInvoiceNumberLength)
            return InvoiceErrors.InvalidDefinition();

        if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length > MaxCustomerNameLength)
            return InvoiceErrors.InvalidDefinition();

        if (couponDiscount < 0m || tax < 0m)
            return InvoiceErrors.InvalidDefinition();

        if (lines.Any(x => x.Quantity <= 0 || x.UnitPrice < 0m || x.Discount < 0m))
            return InvoiceErrors.InvalidDefinition();

        var subtotal = lines.Sum(x => x.UnitPrice * x.Quantity);
        var lineDiscounts = lines.Sum(x => x.Discount);

        if (lineDiscounts + couponDiscount > subtotal)
            return InvoiceErrors.InvalidDefinition();

        var invoice = new Invoice
        {
            Id = InvoiceId.From(Guid.NewGuid()),
            InvoiceNumber = trimmedNumber,
            InvoiceDate = issuedAtUtc,
            OrderId = orderId,
            PaymentId = paymentId,
            UserId = userId,
            CustomerName = trimmedName,
            CustomerPhone = (customerPhone ?? string.Empty).Trim(),
            CustomerEmail = (customerEmail ?? string.Empty).Trim(),
            Subtotal = subtotal,
            // The single discount total includes the coupon, so a reader never adds them twice (s10.1).
            Discount = lineDiscounts + couponDiscount,
            CouponCode = string.IsNullOrWhiteSpace(couponCode) ? null : couponCode.Trim(),
            CouponDiscount = couponDiscount,
            Tax = tax,
            FinalAmount = subtotal - lineDiscounts - couponDiscount + tax,
            PaymentStatus = PaymentStatus.Successful,
        };

        foreach (var line in lines)
            invoice._items.Add(InvoiceItemEntity.Create(invoice.Id, line));

        return invoice;
    }

    #endregion
}

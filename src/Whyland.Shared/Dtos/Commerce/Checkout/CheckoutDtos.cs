using Whyland.Shared.Dtos.Commerce.Cart;

namespace Whyland.Shared.Dtos.Commerce.Checkout;

/// <summary>
/// The customer values an order and its invoice are stamped with (s10.1).
/// </summary>
/// <param name="FullName">Full name built from the account names.</param>
/// <param name="PhoneNumber">The number the checkout requires, or null when the account has none.</param>
/// <param name="Email">E-mail address, or null when the account has none.</param>
public sealed record CheckoutCustomerDto(string FullName, string? PhoneNumber, string? Email);

/// <summary>
/// The customer as the checkout page shows it in its (read-only) fields. The name is split because the
/// page has a field per part; <see cref="CheckoutCustomerDto.FullName"/> is what the invoice snapshots.
/// </summary>
/// <param name="FirstName">Given name as stored.</param>
/// <param name="LastName">Family name as stored.</param>
/// <param name="PhoneNumber">The required number, or null when the account has none.</param>
/// <param name="Email">E-mail address, or null when the account has none.</param>
public sealed record CheckoutCustomerFieldsDto(
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? Email);

/// <summary>
/// Step one of the checkout: the cart priced by the server, the coupon state and who is buying (s13.4.1).
/// </summary>
/// <param name="Items">The purchasable lines with their effective prices.</param>
/// <param name="Subtotal">Sum of the line totals after the course-level discounts.</param>
/// <param name="CouponCode">The applied coupon code, or null when none is applied.</param>
/// <param name="CouponDiscount">The discount the coupon grants; 0 without a coupon.</param>
/// <param name="TotalAmount">The payable amount: subtotal minus the coupon discount.</param>
/// <param name="CustomerFirstName">Given name the order will be stamped with.</param>
/// <param name="CustomerLastName">Family name the order will be stamped with.</param>
/// <param name="CustomerPhone">The phone the order will be stamped with, or null when the account has none.</param>
/// <param name="CustomerEmail">The e-mail the order will be stamped with, or null when the account has none.</param>
/// <param name="CouponRemoved">True when a stored coupon was no longer valid and was dropped.</param>
public sealed record CheckoutSummaryDto(
    IReadOnlyList<CartItemDto> Items,
    decimal Subtotal,
    string? CouponCode,
    decimal CouponDiscount,
    decimal TotalAmount,
    string CustomerFirstName,
    string CustomerLastName,
    string? CustomerPhone,
    string? CustomerEmail,
    bool CouponRemoved);

/// <summary>
/// The answer to «start the payment»: the order that was opened and where the customer is sent (s13.4.2).
/// </summary>
/// <param name="OrderId">The pending order.</param>
/// <param name="RedirectUrl">The gateway address the browser is redirected to.</param>
public sealed record CheckoutPaymentRequestDto(Guid OrderId, string RedirectUrl);

/// <summary>
/// The order as the payment result page renders it: what was bought, what was discounted and how the
/// payment ended (s13.4.3).
/// </summary>
/// <param name="Id">The order identifier.</param>
/// <param name="Status">Stored numeric value of the order state.</param>
/// <param name="TotalAmount">The payable amount that was charged.</param>
/// <param name="CouponCode">The coupon that was applied, when one was.</param>
/// <param name="CouponDiscountAmount">The coupon discount that was applied.</param>
/// <param name="CreatedAt">UTC time the order was placed.</param>
/// <param name="PaymentMethod">Stored numeric value of the gateway, when a payment exists.</param>
/// <param name="PaymentStatus">Stored numeric value of the payment state, when a payment exists.</param>
/// <param name="TrackingNumber">The gateway reference, when the payment succeeded.</param>
/// <param name="InvoiceId">The invoice that was issued, so the page can link to it.</param>
/// <param name="InvoiceNumber">The invoice number, when the invoice exists.</param>
/// <param name="Lines">The order lines with their price snapshots.</param>
public sealed record OrderSummaryDto(
    Guid Id,
    int Status,
    decimal TotalAmount,
    string? CouponCode,
    decimal CouponDiscountAmount,
    DateTime CreatedAt,
    int? PaymentMethod,
    int? PaymentStatus,
    string? TrackingNumber,
    Guid? InvoiceId,
    string? InvoiceNumber,
    IReadOnlyList<OrderSummaryLineDto> Lines);

/// <summary>One line of the order summary.</summary>
/// <param name="CourseId">The purchased course.</param>
/// <param name="Name">Course name at purchase time.</param>
/// <param name="Slug">Public slug, used for the link back to the course.</param>
/// <param name="Quantity">Seats on the line.</param>
/// <param name="UnitPrice">Effective price of one seat, which is what was charged.</param>
/// <param name="TotalPrice">Line total.</param>
/// <param name="ListPrice">The course's current list price, only so the page can show the course-level
/// discount; the money that matters on this line is <paramref name="UnitPrice"/>.</param>
public sealed record OrderSummaryLineDto(
    long CourseId,
    string Name,
    string Slug,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    decimal? ListPrice = null);

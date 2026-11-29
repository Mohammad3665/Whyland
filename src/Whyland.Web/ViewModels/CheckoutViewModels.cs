using Whyland.Domain.Model.Commerce.Order.Enums;
using Whyland.Domain.Model.Commerce.Payment.Enums;
using Whyland.Shared.Dtos.Commerce.Checkout;

namespace Whyland.Web.ViewModels;

/// <summary>
/// Step one of the checkout («تسویه حساب - اطلاعات»): the customer fields, the coupon card and the
/// priced order summary (s13.4.1).
/// </summary>
public sealed class CheckoutViewModel
{
    /// <summary>The summary the application layer computed; never a total from the browser.</summary>
    public CheckoutSummaryDto Summary { get; init; } =
        new([], 0m, null, 0m, 0m, string.Empty, string.Empty, null, null, false);
}

/// <summary>
/// Step two of the checkout («تسویه حساب - پرداخت»): the payment methods this deployment can settle and
/// the same order summary (s13.4.2).
/// </summary>
public sealed class CheckoutPaymentViewModel
{
    /// <summary>The summary the application layer computed.</summary>
    public CheckoutSummaryDto Summary { get; init; } =
        new([], 0m, null, 0m, 0m, string.Empty, string.Empty, null, null, false);

    /// <summary>The methods offered on this page.</summary>
    public IReadOnlyList<PaymentMethod> Methods { get; init; } = [];

    /// <summary>The method the form preselects.</summary>
    public PaymentMethod DefaultMethod { get; init; }
}

/// <summary>
/// Step three of the checkout («نتیجه پرداخت»): the order as it stands and the invoice it produced, if
/// any (s13.4.3).
/// </summary>
public sealed class PaymentResultViewModel
{
    /// <summary>The order summary read back through the checkout query.</summary>
    public OrderSummaryDto Order { get; init; } = null!;

    /// <summary>Whether the order is paid, which is what picks the state of the page.</summary>
    public bool IsPaid => Order.Status == (int)OrderStatus.Paid;

    /// <summary>Whether the payment is still waiting (a callback that never arrived).</summary>
    public bool IsPending => Order.Status == (int)OrderStatus.Pending;

    /// <summary>Whether the page has to show the failure state.</summary>
    public bool IsFailed => !IsPaid && !IsPending;
}

/// <summary>The local stand-in of a gateway page: the handle and the two outcomes (s9.8).</summary>
/// <param name="Authority">The attempt the page belongs to.</param>
public sealed record SimulatedGatewayViewModel(string Authority);

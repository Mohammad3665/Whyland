using Microsoft.Extensions.Options;
using Whyland.Application.Common.Options;
using Whyland.Application.Features.Commerce.Cart.Commands.ApplyCoupon;
using Whyland.Application.Features.Commerce.Cart.Commands.RemoveCoupon;
using Whyland.Application.Features.Commerce.Checkout.Commands.CreateOrder;
using Whyland.Application.Features.Commerce.Checkout.Commands.ProcessPaymentCallback;
using Whyland.Application.Features.Commerce.Checkout.Queries.GetCheckoutSummary;
using Whyland.Application.Features.Commerce.Checkout.Queries.GetOrderSummary;
using Whyland.Domain.Model.Commerce.Order.Identifiers;
using Whyland.Domain.Model.Commerce.Payment.Enums;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>The purchase flow in the three steps the screens are built for: information, payment and result .</summary>
/// <param name="dispatcher">Sends the checkout commands and queries to the application layer.</param>
/// <param name="currentUser">Supplies the signed-in user id.</param>
/// <param name="paymentOptions">Tells which gateway this deployment runs, so the page offers only that.</param>
[Authorize]
public sealed class CheckoutController(
    IDispatcher dispatcher,
    ICurrentUserService currentUser,
    IOptions<PaymentOptions> paymentOptions) : Controller
{
    #region Step 1 — information

    /// <summary>Renders the customer fields, the coupon card and the order summary.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(new GetCheckoutSummaryQuery(userId.Value), ct);

        if (result.IsFailure)
            return BackToCart(result.Error.Description);

        if (result.Data!.Items.Count == 0)
            return BackToCart("سبد خرید شما خالی است.");

        return View(new CheckoutViewModel { Summary = result.Data });
    }

    /// <summary>Applies a discount code to the cart from the checkout page, with the same rules as the cart page .</summary>
    /// <param name="code">The code the customer typed.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(RateLimitingExtensions.CouponPolicy)]
    public async Task<IActionResult> ApplyCoupon(string code, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(new ApplyCouponCommand(userId.Value, code ?? string.Empty), ct);

        if (result.IsFailure)
            TempData["CartError"] = result.Error.Description;
        else
            TempData["CartMessage"] = "کد تخفیف اعمال شد.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Removes the coupon from the cart, restoring the undiscounted total.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCoupon(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(new RemoveCouponCommand(userId.Value), ct);

        if (result.IsFailure)
            TempData["CartError"] = result.Error.Description;
        else
            TempData["CartMessage"] = "کد تخفیف حذف شد.";

        return RedirectToAction(nameof(Index));
    }

    #endregion

    #region Step 2 — payment

    /// <summary>Renders the payment method and the order summary.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public async Task<IActionResult> Payment(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(new GetCheckoutSummaryQuery(userId.Value), ct);

        if (result.IsFailure)
            return BackToCart(result.Error.Description);

        if (result.Data!.Items.Count == 0)
            return BackToCart("سبد خرید شما خالی است.");

        var methods = AvailableMethods();

        return View(new CheckoutPaymentViewModel
        {
            Summary = result.Data,
            Methods = methods,
            // ZarinPal is the real gateway here, so it is preselected whenever it is offered.
            DefaultMethod = methods.Contains(PaymentMethod.ZarinPal)
                ? PaymentMethod.ZarinPal
                : methods[0],
        });
    }

    /// <summary>Creates the pending order and its payment attempt, then sends the browser to the gateway.</summary>
    /// <param name="paymentMethod">The method the customer chose.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(PaymentMethod paymentMethod, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        if (!AvailableMethods().Contains(paymentMethod))
        {
            TempData["CartError"] = "روش پرداخت انتخاب‌شده در دسترس نیست.";
            return RedirectToAction(nameof(Payment));
        }

        // The absolute return address is composed here, from the origin this request actually arrived
        // on: the application layer must not guess a public address.
        var callbackUrl = Url.Action(
            nameof(Callback),
            "Checkout",
            values: null,
            protocol: Request.Scheme,
            host: Request.Host.Value);

        if (string.IsNullOrWhiteSpace(callbackUrl))
        {
            TempData["CartError"] = "آدرس بازگشت از درگاه ساخته نشد؛ لطفاً مجدداً تلاش کنید.";
            return RedirectToAction(nameof(Payment));
        }

        var result = await dispatcher.Send(
            new CreateOrderCommand(userId.Value, paymentMethod, callbackUrl),
            ct);

        if (result.IsFailure)
        {
            TempData["CartError"] = result.Error.Description;
            return RedirectToAction(nameof(Payment));
        }

        return Redirect(result.Data!.RedirectUrl);
    }

    #endregion

    #region Step 3 — result

    /// <summary>Receives the gateway's return, settles the attempt and sends the customer to the result page.</summary>
    /// <param name="authority">The provider's handle for the attempt.</param>
    /// <param name="status">The provider's own outcome flag; <c>OK</c> when it says the money was taken.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Callback(string? authority, string? status, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(authority))
            return BackToCart("پاسخ درگاه پرداخت معتبر نیست.");

        var reportsSuccess = string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase);

        var result = await dispatcher.Send(
            new ProcessPaymentCallbackCommand(authority, reportsSuccess),
            ct);

        if (result.IsFailure)
            return BackToCart(result.Error.Description);

        return RedirectToAction(nameof(Result), new { id = result.Data!.OrderId });
    }

    /// <summary>Renders the paid or failed state of one order and links to its invoice.</summary>
    /// <param name="id">The order the customer is coming back to.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpGet]
    public async Task<IActionResult> Result(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(
            new GetOrderSummaryQuery(userId.Value, OrderId.From(id)),
            ct);

        if (result.IsFailure)
        {
            TempData["CartError"] = result.Error.Description;
            return RedirectToAction(nameof(HomeController.Index), "Home");
        }

        return View(new PaymentResultViewModel { Order = result.Data! });
    }

    #endregion

    #region Simulated gateway

    /// <summary>The local stand-in of a payment page: it serves the demo bank-gateway and SnappPay attempts, which are opened by the in-process simulator even when ZarinPal is the real provider.</summary>
    /// <param name="authority">The attempt the page belongs to.</param>
    /// <returns>The rendered view.</returns>
    [AllowAnonymous]
    [HttpGet("checkout/simulate/{authority}")]
    public IActionResult Simulate(string authority)
    {
        // Only the simulator's own handles are shown here; a real provider handle has no page of ours.
        // The simulator prefixes every handle it mints with "SIM".
        if (string.IsNullOrWhiteSpace(authority)
            || !authority.StartsWith("SIM", StringComparison.Ordinal))
        {
            return NotFound();
        }

        return View(new SimulatedGatewayViewModel(authority));
    }

    #endregion

    /// <summary>Sends the customer back to the cart with the reason the checkout could not open.</summary>
    /// <param name="error">The message to show.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    private IActionResult BackToCart(string? error)
    {
        TempData["CartError"] = error;
        return RedirectToAction(nameof(CartController.Index), "Cart");
    }

    /// <summary>Whether this deployment runs the in-process simulator instead of a real provider.</summary>
    /// <returns>True when the in-process simulator handles payments.</returns>
    private bool UsesSimulator() =>
        !string.Equals(paymentOptions.Value.Provider, "ZarinPal", StringComparison.OrdinalIgnoreCase);

    /// <summary>The methods this checkout offers.</summary>
    /// <returns>The payment methods the shop accepts.</returns>
    private IReadOnlyList<PaymentMethod> AvailableMethods() =>
        UsesSimulator()
            ? [PaymentMethod.BankGateway]
            : [PaymentMethod.BankGateway, PaymentMethod.ZarinPal, PaymentMethod.SnappPay];

    /// <summary>Sends a request without a usable session back to the sign-in page.</summary>
    /// <returns>A redirect to the sign-in page.</returns>
    private IActionResult SignInAgain() =>
        RedirectToAction(nameof(AccountController.Login), "Account");
}

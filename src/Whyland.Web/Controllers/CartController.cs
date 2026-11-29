using Whyland.Application.Features.Commerce.Cart.Commands.AddToCart;
using Whyland.Application.Features.Commerce.Cart.Commands.ApplyCoupon;
using Whyland.Application.Features.Commerce.Cart.Commands.ClearCart;
using Whyland.Application.Features.Commerce.Cart.Commands.RemoveCoupon;
using Whyland.Application.Features.Commerce.Cart.Commands.RemoveFromCart;
using Whyland.Application.Features.Commerce.Cart.Queries.GetCart;
using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Shared.Dtos.Commerce.Cart;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>
/// The signed-in user's cart (s13.3): the stored courses with the prices and subtotal the server
/// computed, a remove button per line and a clear button for the whole basket.
/// </summary>
/// <remarks>
/// The account id always comes from the cookie; the page never accepts one from the browser. Every
/// action that changes the cart is a form post with the antiforgery token, and every one of them
/// answers by returning to this page with a toast, so the totals on screen are never a stale guess.
/// </remarks>
/// <param name="dispatcher">Sends the cart commands and queries to the application layer.</param>
/// <param name="currentUser">Supplies the signed-in user id for every action.</param>
[Authorize]
public sealed class CartController(IDispatcher dispatcher, ICurrentUserService currentUser) : Controller
{
    #region Reads

    /// <summary>Renders the cart, or its empty state.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(new GetCartQuery(userId.Value), ct);

        if (result.IsFailure)
            ViewData["Error"] = result.Error.Description;

        return View(new CartViewModel
        {
            Cart = result.IsSuccess ? result.Data : new CartDto([], 0m, 0, null, 0m, 0m),
        });
    }

    #endregion

    #region Mutations

    /// <summary>
    /// Adds one course to the cart. The quantity is accepted because the button posts it, but a
    /// course is a one-seat entitlement, so the domain normalizes it (s9.3.1).
    /// </summary>
    /// <param name="courseId">The course the button belonged to.</param>
    /// <param name="quantity">Seats requested; normalized to one.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(long courseId, int quantity = 1, CancellationToken ct = default)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(
            new AddToCartCommand(userId.Value, CourseId.From(courseId), quantity), ct);

        if (result.IsFailure)
            TempData["CartError"] = result.Error.Description;
        else
            TempData["CartMessage"] = "دوره به سبد خرید اضافه شد.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Removes one course from the cart.</summary>
    /// <param name="courseId">The course the remove button belonged to.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(long courseId, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(
            new RemoveFromCartCommand(userId.Value, CourseId.From(courseId)), ct);

        if (result.IsFailure)
            TempData["CartError"] = result.Error.Description;
        else
            TempData["CartMessage"] = "دوره از سبد خرید حذف شد.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Applies a discount code to the cart. The discount itself is never stored or accepted from the
    /// browser: only the code is kept and the amount is recomputed by the server (s9.3.3).
    /// </summary>
    /// <param name="code">The code the customer typed.</param>
    /// <param name="ct">A token to cancel the request.</param>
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

    /// <summary>Removes the applied discount code; the totals go back to the undiscounted amount.</summary>
    /// <param name="ct">A token to cancel the request.</param>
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

    /// <summary>Empties the cart.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return SignInAgain();

        var result = await dispatcher.Send(new ClearCartCommand(userId.Value), ct);

        if (result.IsFailure)
            TempData["CartError"] = result.Error.Description;
        else
            TempData["CartMessage"] = "سبد خرید خالی شد.";

        return RedirectToAction(nameof(Index));
    }

    #endregion

    /// <summary>Sends a request without a usable session back to the sign-in page.</summary>
    private IActionResult SignInAgain() =>
        RedirectToAction(nameof(AccountController.Login), "Account");
}

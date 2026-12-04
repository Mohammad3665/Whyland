using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Whyland.Application.Common.Validation;
using Whyland.Application.Features.Auth.ExternalLogin;
using Whyland.Application.Features.Auth.Login.LoginWithPassword;
using Whyland.Application.Features.Auth.Login.RequestLoginCode;
using Whyland.Application.Features.Auth.Login.VerifyLoginCode;
using Whyland.Application.Features.Auth.Registration.CompleteRegistration;
using Whyland.Shared.Dtos.Identity;
using Whyland.Web.Common.Identity;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>The public, anonymous sign-in / registration flow.</summary>
[AllowAnonymous]
// Every step of this flow sends an SMS or checks a password, so the whole controller shares one
// per-caller budget instead of each action trusting the page's own cooldown.
[EnableRateLimiting(RateLimitingExtensions.AuthPolicy)]
public class AccountController(IDispatcher dispatcher, ILogger<AccountController> logger) : Controller
{
    #region Fields
    /// <summary>The only external provider wired so far.</summary>
    private const string GoogleProvider = "Google";

    /// <summary>Claim the Google handler fills with the account's public profile picture.</summary>
    private const string GooglePictureClaim = "urn:google:picture";

    /// <summary>Claim the Google handler fills with whether it vouches for the released address.</summary>
    private const string GoogleEmailVerifiedClaim = "urn:google:email_verified";

    /// <summary>Claim the Google handler fills with the published birthday, when the project reads it.</summary>
    private const string GoogleBirthDateClaim = "birthdate";

    /// <summary>Claim the Google handler fills with the published gender, when the project reads it.</summary>
    private const string GoogleGenderClaim = "gender";
    #endregion
    /// <summary>Renders the single login page (step 1 shown; steps 2 and 3 are toggled by JS).</summary>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpGet]
    public IActionResult Login()
    {
        // An account that is already signed in has nothing to do on the sign-in form: showing it to a
        // live session makes the session look lost, which is what a bounced admin would see.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel());
    }

    /// <summary>The page the cookie handler sends a signed-in request to when a policy rejects it (AccessDeniedPath).</summary>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public IActionResult AccessDenied() => View();

    /// <summary>Step 1 — issues and sends a login code. Returns the normalized phone so every later step talks about the exact value stored in the database.</summary>
    /// <param name="model">The submitted form.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    [HttpPost]
    public async Task<IActionResult> SendCode([FromBody] LoginViewModel model, CancellationToken ct)
    {
        if (!IsSameOriginRequest())
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, error = "درخواست نامعتبر است." });

        if (model is null || string.IsNullOrWhiteSpace(model.PhoneNumber))
            return Json(new { success = false, error = "شماره موبایل را وارد کنید." });

        var phone = Normalize(model.PhoneNumber);
        var result = await dispatcher.Send(new RequestLoginCodeCommand(phone), ct);
        if (result.IsFailure)
            return Json(new { success = false, error = result.Error.Description ?? "خطا در ارسال کد." });

        return Json(new { success = true, phoneNumber = phone });
    }

    /// <summary>Step 2 — verifies the code. Existing, active account → signs in and returns the index as redirect target; brand-new phone → returns a registration ticket (no navigation).</summary>
    /// <param name="model">The submitted form.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    [HttpPost]
    public async Task<IActionResult> VerifyCode([FromBody] LoginViewModel model, CancellationToken ct)
    {
        if (!IsSameOriginRequest())
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, error = "درخواست نامعتبر است." });

        if (model is null || string.IsNullOrWhiteSpace(model.PhoneNumber) || string.IsNullOrWhiteSpace(model.Code))
            return Json(new { success = false, error = "کد تأیید را وارد کنید." });

        var result = await dispatcher.Send(
            // The code is compared against a hash, so its digits are converted here: a code typed
            // or pasted with a Persian keyboard verifies exactly like its Latin spelling.
            new VerifyLoginCodeCommand(model.PhoneNumber.Trim(), Digits.ToLatin(model.Code)), ct);

        if (result.IsFailure)
            return Json(new { success = false, error = result.Error.Description ?? "کد نامعتبر است." });

        var outcome = result.Data!;

        // Existing account → cookie issued; the page then navigates to the index once.
        if (outcome.User is not null)
        {
            await SignInAsync(outcome.User);
            return Json(new { success = true, requiresRegistration = false, redirectUrl = "/" });
        }

        // New phone → stay on the page and advance to step 3 with the ticket.
        return Json(new { success = true, requiresRegistration = true, ticket = outcome.RegistrationTicket });
    }

    /// <summary>Step 3 — creates the account from the ticket and signs the user in.</summary>
    /// <param name="model">The submitted form.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    [HttpPost]
    public async Task<IActionResult> CompleteRegistration([FromBody] LoginViewModel model, CancellationToken ct)
    {
        if (!IsSameOriginRequest())
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, error = "درخواست نامعتبر است." });

        if (model is null || string.IsNullOrWhiteSpace(model.Ticket))
            return Json(new { success = false, error = "درخواست ثبت‌نام نامعتبر است." });

        if (string.IsNullOrWhiteSpace(model.FirstName) || string.IsNullOrWhiteSpace(model.LastName))
            return Json(new { success = false, error = "نام و نام خانوادگی را وارد کنید." });

        var result = await dispatcher.Send(
            new CompleteRegistrationCommand(
                model.Ticket,
                model.FirstName.Trim(),
                model.LastName.Trim(),
                model.Password),
            ct);

        if (result.IsFailure)
        {
            // Stale/expired ticket → the page restarts the flow at step 1 (still same URL).
            if (result.Error.Code == "User.InvalidTicket")
                return Json(new { success = false, error = result.Error.Description, restart = true });

            return Json(new { success = false, error = result.Error.Description ?? "خطا در ثبت‌نام." });
        }

        await SignInAsync(result.Data!);
        return Json(new { success = true, redirectUrl = "/" });
    }

    /// <summary>Password tab — signs in with the locally stored password, by phone number only.</summary>
    /// <param name="model">The submitted form.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    [HttpPost]
    public async Task<IActionResult> LoginWithPassword([FromBody] LoginViewModel model, CancellationToken ct)
    {
        if (!IsSameOriginRequest())
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, error = "درخواست نامعتبر است." });

        if (model is null || string.IsNullOrWhiteSpace(model.PhoneNumber) || string.IsNullOrWhiteSpace(model.Password))
            return Json(new { success = false, error = "شماره موبایل و رمز عبور را وارد کنید." });

        var result = await dispatcher.Send(
            new LoginWithPasswordCommand(model.PhoneNumber, model.Password), ct);

        if (result.IsFailure)
            return Json(new { success = false, error = result.Error.Description ?? "ورود ناموفق بود." });

        await SignInAsync(result.Data!);
        return Json(new { success = true, redirectUrl = "/" });
    }

    /// <summary>Starts the Google round trip. The provider never signs anyone in directly: it produces a temporary external principal that <see cref="ExternalCallback"/> resolves to a local account .</summary>
    /// <param name="provider">Authentication scheme to challenge, currently always "Google".</param>
    /// <returns>The rendered page, or a not-found response.</returns>
    [HttpGet]
    public IActionResult ExternalChallenge(string provider = GoogleProvider)
    {
        if (!string.Equals(provider, GoogleProvider, StringComparison.Ordinal))
            return NotFound();

        return Challenge(new AuthenticationProperties { RedirectUri = "/Account/ExternalCallback" }, provider);
    }

    /// <summary>Receives the external principal after Google redirected back and signs in the account it resolves to — an existing link, or a fresh phone-less one created on this first visit.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpGet]
    public async Task<IActionResult> ExternalCallback(CancellationToken ct)
    {
        var external = await HttpContext.AuthenticateAsync(ServiceCollectionExtensions.ExternalAuthenticationScheme);

        if (!external.Succeeded || external.Principal is null)
        {
            // Google did redirect back to us, so the round trip worked and this is about the
            // short-lived ticket: without a line here the whole flow looks like a silent no-op.
            logger.LogWarning(
                "External sign-in ticket could not be read: {Failure}",
                external.Failure?.Message ?? "no ticket cookie was presented");

            return RedirectToAction(nameof(Login));
        }

        // The temporary principal is dropped as soon as it has been read; it must not survive
        // in a cookie that a later request could replay.
        await HttpContext.SignOutAsync(ServiceCollectionExtensions.ExternalAuthenticationScheme);

        var identity = new ExternalIdentityDto(
            Provider: GoogleProvider,
            ProviderKey: external.Principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            Email: external.Principal.FindFirstValue(ClaimTypes.Email),
            EmailVerified: bool.TryParse(
                external.Principal.FindFirstValue(GoogleEmailVerifiedClaim), out var emailVerified) && emailVerified,
            FirstName: external.Principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty,
            LastName: external.Principal.FindFirstValue(ClaimTypes.Surname) ?? string.Empty,
            Picture: external.Principal.FindFirstValue(GooglePictureClaim),
            BirthDate: ParseBirthDate(
                external.Principal.FindFirstValue(GoogleBirthDateClaim)
                ?? external.Principal.FindFirstValue(ClaimTypes.DateOfBirth)),
            Gender: external.Principal.FindFirstValue(GoogleGenderClaim)
                ?? external.Principal.FindFirstValue(ClaimTypes.Gender));

        if (string.IsNullOrEmpty(identity.ProviderKey))
        {
            // Only the claim types are logged — never the values.
            logger.LogWarning(
                "External principal carried no subject id; claims received: {Claims}",
                string.Join(", ", external.Principal.Claims.Select(c => c.Type)));

            return RedirectToAction(nameof(Login));
        }

        var result = await dispatcher.Send(new ExternalLoginCallbackCommand(identity), ct);

        if (result.IsFailure)
        {
            logger.LogWarning(
                "External sign-in rejected ({ErrorCode}): {ErrorDescription}",
                result.Error.Code,
                result.Error.Description);

            return RedirectToAction(nameof(Login));
        }

        await SignInAsync(result.Data!);
        return RedirectToAction("Index", "Home");
    }

    /// <summary>Signs the user out and returns to the public index.</summary>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    #region Helpers
    /// <summary>Issues the auth cookie from a successful login result.</summary>
    /// <param name="user">The user.</param>
    private async Task SignInAsync(AuthenticatedUserDto user)
    {
        var principal = ClaimsPrincipalFactory.Create(user);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true });
    }

    /// <summary>CSRF guard for the token-less JSON endpoints: the Origin header (or Referer as fallback) must point back at this same host. Requests carrying neither are rejected.</summary>
    /// <returns>True when the Origin header names this host.</returns>
    private bool IsSameOriginRequest()
    {
        var origin = Request.Headers.Origin.FirstOrDefault();
        if (!string.IsNullOrEmpty(origin))
            return IsThisHost(origin);

        var referer = Request.Headers.Referer.FirstOrDefault();
        if (!string.IsNullOrEmpty(referer))
            return IsThisHost(referer);

        return false;
    }

    /// <summary>True when the given absolute URL targets the host serving this request.</summary>
    /// <param name="url">The url.</param>
    /// <returns>True when the absolute URL targets this host.</returns>
    private bool IsThisHost(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        string.Equals(uri.Host, Request.Host.Host, StringComparison.OrdinalIgnoreCase);

    /// <summary>The claim as a calendar date; a missing or malformed value simply means "not released".</summary>
    /// <param name="value">The submitted date text.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    private static DateOnly? ParseBirthDate(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    /// <summary>Normalizes Persian/international formats to 09xxxxxxxxx (idempotent; the same helper the command handlers use, so one number has exactly one spelling everywhere).</summary>
    /// <param name="phone">The phone.</param>
    /// <returns>The number in <c>09xxxxxxxxx</c> form.</returns>
    private static string Normalize(string phone) => PhoneNormalizer.Normalize(phone);
    #endregion
}

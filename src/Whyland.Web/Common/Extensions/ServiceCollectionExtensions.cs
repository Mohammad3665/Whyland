using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Whyland.Application;
using Whyland.Application.Common.Authorization;
using Whyland.Application.Common.Options;
using Whyland.Infrastructure;
using Whyland.Web.Common.Json;
using Whyland.Web.Common.ModelBinding;
using Whyland.Web.Common.Sanitization;

namespace Whyland.Web.Common.Extensions;

/// <summary>
/// DI registration helpers for the web layer, shared by the host and
/// the MVC/Razor Pages endpoints.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Scheme of the short-lived cookie that holds an external (Google) result while the person
    /// proves a local account. It is deliberately separate from the auth cookie: an external
    /// identity alone must never sign anyone in (s5.4).
    /// </summary>
    public const string ExternalAuthenticationScheme = "Whyland.External";

    /// <summary>Configuration keys holding the Google OAuth client credentials.</summary>
    private const string GoogleClientIdKey = "Auth:GoogleClientId";

    /// <summary>Configuration keys holding the Google OAuth client credentials.</summary>
    private const string GoogleClientSecretKey = "Auth:GoogleClientSecret";

    /// <summary>
    /// Turns on reading the birthday and gender the Google account publishes. Off by default: both
    /// scopes are restricted, and a consent screen that has not approved them refuses the whole
    /// sign-in, so the picture and names keep working while this stays off.
    /// </summary>
    private const string GooglePersonalDetailsKey = "Auth:GoogleReadPersonalDetails";

    /// <summary>Claim type the callback reads the published picture from.</summary>
    private const string GooglePictureClaim = "urn:google:picture";

    /// <summary>Claim type telling whether Google vouches for the address it released.</summary>
    private const string GoogleEmailVerifiedClaim = "urn:google:email_verified";

    /// <summary>Scope that lets the app read the birthday on the Google account.</summary>
    private const string GoogleBirthdayScope = "https://www.googleapis.com/auth/user.birthday.read";

    /// <summary>Scope that lets the app read the gender on the Google account.</summary>
    private const string GoogleGenderScope = "https://www.googleapis.com/auth/user.gender.read";

    /// <summary>People API call returning those two fields for the signed-in account.</summary>
    private const string GooglePeopleEndpoint =
        "https://people.googleapis.com/v1/people/me?personFields=birthdays,genders";

    /// <summary>
    /// Single source of truth for "may we offer Google sign-in". Registration below and the login
    /// page both ask this, so a deployment without keys renders no button instead of an error page.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    public static bool HasGoogleCredentials(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[GoogleClientIdKey]) &&
        !string.IsNullOrWhiteSpace(configuration[GoogleClientSecretKey]);

    /// <summary>
    /// The largest request body the host accepts: the bigger of the configured video and attachment
    /// ceilings, plus one megabyte of multipart framing. Bound from the same configuration sections
    /// as the storage adapters, so raising a limit in configuration also raises the transport limit.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The maximum accepted request body in bytes.</returns>
    public static long MaxUploadBytes(IConfiguration configuration)
    {
        var video = configuration.GetValue<long?>("EpisodeVideo:MaxFileSizeBytes") ?? 500L * 1024 * 1024;
        var attachment = configuration.GetValue<long?>("EpisodeAttachment:MaxAttachmentSizeBytes") ?? 100L * 1024 * 1024;

        return Math.Max(video, attachment) + (1024 * 1024);
    }

    /// <summary>
    /// Registers infrastructure and application services, MVC, the HTTP
    /// context accessor, problem details and the AdminPanelAccess
    /// authorization policy (requires the Dashboard.View permission).
    /// </summary>
    /// <param name="services">The service collection being configured.</param>
    /// <param name="configuration">Application configuration used by the infrastructure registration.</param>
    /// <param name="environment">The hosting environment, used to decide whether the auth cookie should require HTTPS (production) or not (development).
    /// </param>
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment
    )
    {
        services.AddInfrastructure(configuration);
        services.AddApplication();
        services.AddPresentation();
        services.AddControllersWithViews();

        // Numbers may be typed with Persian or Arabic-Indic digits anywhere in the UI, so the
        // numeric binders used by Razor Pages and MVC convert them before parsing. Options are
        // shared by both, which is why this is registered once here instead of per Add* call.
        services.Configure<MvcOptions>(options =>
        {
            // First: every string and every form object is cleaned as it is bound, which is what
            // reaches Razor Pages handler arguments as well as controller parameters (s7.2.2).
            options.ModelBinderProviders.Insert(0, new SanitizingModelBinderProvider(options.ModelBinderProviders));
            // Then: a wrapped key is a single value on the wire, not the complex object the default
            // binder would look for under "Id.Value".
            options.ModelBinderProviders.Insert(1, new StronglyTypedIdModelBinderProvider());
            options.ModelBinderProviders.Insert(2, new EasternDigitsModelBinderProvider());
        });

        // The [FromBody] half of the same translation: a JSON payload carries the raw key, so the
        // reorder endpoints deserialize their row list instead of receiving null.
        services.Configure<Microsoft.AspNetCore.Mvc.JsonOptions>(options =>
            options.JsonSerializerOptions.Converters.Add(new StronglyTypedIdJsonConverterFactory()));

        services.AddHttpContextAccessor();

        // Episode videos and attachments are uploaded as multipart forms; the default 128 MB
        // multipart cap would refuse a configured 500 MB video before the storage adapter sees it.
        services.Configure<FormOptions>(options =>
            options.MultipartBodyLengthLimit = MaxUploadBytes(configuration));

        services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));
        // The slow-handler threshold shares the Observability section with the HTTP one, so both
        // "slow request" and "slow query" are configured in the same place (s14.4.3).
        services.Configure<PerformanceOptions>(configuration.GetSection(PerformanceOptions.SectionName));
        services.Configure<AdminAccountOptions>(configuration.GetSection(AdminAccountOptions.SectionName));
        services.Configure<DataSeedingOptions>(configuration.GetSection(DataSeedingOptions.SectionName));

        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                // Sign-in and access-denied are two different answers. Pointing both at the login page
                // sent an already signed-in account back to the form whenever a policy rejected it,
                // which reads as "your session is broken" instead of "this account may not do that".
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;

                // The permission claims a session was issued with are re-read from the database when
                // they go stale, so a signed-in account is never locked out by a key added after it
                // signed in.
                options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = PermissionClaimRefresh.ValidatePrincipalAsync,
                };

                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                // Secure only in production; dev runs over plain http://localhost.
                options.Cookie.SecurePolicy = environment.IsDevelopment()
                    ? CookieSecurePolicy.None
                    : CookieSecurePolicy.Always;
            })
            .AddGoogleExternalLogin(configuration, environment);
        // NOTE: Mapster (mapper + config) is registered once by AddMapping inside
        // AddApplication; do not re-register it here or behaviors would double-apply.

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                "AdminPanelAccess",
                policy =>
                {
                    policy.RequireClaim(CustomClaimTypes.Permissions, Permissions.Dashboard.View);
                }
            );
        });

        services.AddProblemDetails();

        return services;
    }

    /// <summary>
    /// Registers Google as an external login provider, but only when its keys are configured —
    /// a deployment without them keeps working and simply renders no Google button (s5.4).
    /// </summary>
    /// <param name="builder">The authentication builder already holding the cookie scheme.</param>
    /// <param name="configuration">Reads Auth:GoogleClientId and Auth:GoogleClientSecret.</param>
    /// <param name="environment">Decides whether the temporary external cookie may run over plain http.</param>
    private static AuthenticationBuilder AddGoogleExternalLogin(
        this AuthenticationBuilder builder,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var clientId = configuration[GoogleClientIdKey];
        var clientSecret = configuration[GoogleClientSecretKey];
        var personalDetails = configuration.GetValue<bool>(GooglePersonalDetailsKey);

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            return builder;

        builder.AddCookie(ExternalAuthenticationScheme, options =>
        {
            options.Cookie.Name = "whyland.external";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.None
                : CookieSecurePolicy.Always;

            // Long enough to finish the OTP step, short enough that an abandoned Google
            // redirect cannot be picked up much later.
            options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
            options.SlidingExpiration = false;
        });

        builder.AddOAuth("Google", options =>
        {
            options.ClientId = clientId;
            options.ClientSecret = clientSecret;
            options.CallbackPath = "/signin-google";
            options.SignInScheme = ExternalAuthenticationScheme;

            options.AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
            options.TokenEndpoint = "https://oauth2.googleapis.com/token";
            options.UserInformationEndpoint = "https://openidconnect.googleapis.com/v1/userinfo";

            options.Scope.Add("openid");
            options.Scope.Add("email");
            options.Scope.Add("profile");

            // Google never puts the birthday or the gender in its user-info response; they are read
            // from the People API with two restricted scopes, so they are opt-in.
            if (personalDetails)
            {
                options.Scope.Add(GoogleBirthdayScope);
                options.Scope.Add(GoogleGenderScope);
            }

            // The subject id is the only stable identifier; names are pre-filled hints, never proofs.
            options.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "sub");
            options.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
            options.ClaimActions.MapJsonKey(ClaimTypes.GivenName, "given_name");
            options.ClaimActions.MapJsonKey(ClaimTypes.Surname, "family_name");

            // The profile avatar starts from this URL on a sign-in, so it has to be mapped: nothing
            // else fills Google's own picture claim, and without this line no avatar ever arrives.
            options.ClaimActions.MapJsonKey(GooglePictureClaim, "picture");

            // Whether Google vouches for the address: only a verified one may be matched against an
            // account that already uses it, because an unverified claim belongs to nobody.
            options.ClaimActions.MapJsonKey(GoogleEmailVerifiedClaim, "email_verified");

            // .NET 10's OAuth handler no longer queries the user-information endpoint itself — it
            // hands OnCreatingTicket an empty JSON document, so the ClaimActions above would map
            // nothing and the principal would carry no subject id. Fetch the profile here, using the
            // handler's own backchannel, and run the mappings against the response.
            options.Events = new OAuthEvents
            {
                OnCreatingTicket = async context =>
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, options.UserInformationEndpoint);
                    request.Headers.Authorization = new AuthenticationHeaderValue(
                        "Bearer",
                        context.TokenResponse.AccessToken
                    );

                    using var response = await context.Backchannel.SendAsync(
                        request,
                        HttpCompletionOption.ResponseHeadersRead,
                        context.HttpContext.RequestAborted
                    );

                    // Without a profile there is no subject id: leave the identity empty and let the
                    // callback refuse the sign-in (fail closed) rather than invent one.
                    if (!response.IsSuccessStatusCode)
                        return;

                    using var user = JsonDocument.Parse(
                        await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted)
                    );

                    context.RunClaimActions(user.RootElement);

                    if (personalDetails)
                        await AddPersonalDetailsAsync(context, context.HttpContext.RequestAborted);
                }
            };

            // Access tokens are not needed — the link stores only the subject id.
            options.SaveTokens = false;
        });

        return builder;
    }

    /// <summary>
    /// Adds the birthday and gender the Google account publishes to the temporary principal, so the
    /// profile row a first sign-in opens can start with them. Everything here is best-effort: a detail
    /// the account did not publish must never keep it out of a sign-in that already succeeded.
    /// </summary>
    /// <param name="context">The ticket being built, holding the access token and its identity.</param>
    /// <param name="ct">A token to cancel the request.</param>
    private static async Task AddPersonalDetailsAsync(OAuthCreatingTicketContext context, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, GooglePeopleEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.TokenResponse.AccessToken);

        using var response = await context.Backchannel.SendAsync(
            request, HttpCompletionOption.ResponseHeadersRead, ct);

        // The scopes may not have been granted; the names, the e-mail and the picture still sign in.
        if (!response.IsSuccessStatusCode)
            return;

        using var people = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));

        if (FirstBirthday(people.RootElement) is { } birthDate)
            context.Identity?.AddClaim(new Claim(
                "birthdate", birthDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

        if (FirstGender(people.RootElement) is { } gender)
            context.Identity?.AddClaim(new Claim("gender", gender));
    }

    /// <summary>
    /// The first birthday on the person that names a real year. A yearless one — Google answers
    /// <c>0000</c> when the account hides it — is not a calendar date the profile can store.
    /// </summary>
    /// <param name="person">The People API response body.</param>
    private static DateOnly? FirstBirthday(JsonElement person)
    {
        if (!person.TryGetProperty("birthdays", out var birthdays) || birthdays.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var entry in birthdays.EnumerateArray())
        {
            if (!entry.TryGetProperty("date", out var date))
                continue;

            if (Integer(date, "year") is not { } year || year < 1)
                continue;

            if (Integer(date, "month") is not { } month || month is < 1 or > 12)
                continue;

            if (Integer(date, "day") is not { } day || day is < 1 or > 31)
                continue;

            var text = string.Format(CultureInfo.InvariantCulture, "{0:D4}-{1:D2}-{2:D2}", year, month, day);

            if (DateOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
                && parsed <= DateOnly.FromDateTime(DateTime.UtcNow))
            {
                return parsed;
            }
        }

        return null;
    }

    /// <summary>The first gender value on the person, e.g. "male", or null when none is set.</summary>
    /// <param name="person">The People API response body.</param>
    private static string? FirstGender(JsonElement person)
    {
        if (!person.TryGetProperty("genders", out var genders) || genders.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var entry in genders.EnumerateArray())
        {
            if (entry.TryGetProperty("value", out var value)
                && value.GetString() is { Length: > 0 } gender)
            {
                return gender;
            }
        }

        return null;
    }

    /// <summary>Reads an optional integer property of a People API date object.</summary>
    private static int? Integer(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.TryGetInt32(out var number) ? number : null;
}

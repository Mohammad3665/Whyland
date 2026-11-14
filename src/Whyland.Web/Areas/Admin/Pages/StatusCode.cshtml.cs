namespace Whyland.Web.Areas.Admin.Pages;

/// <summary>
/// The panel's page for a status code that no endpoint answered (s13.7.1–13.7.3).
/// </summary>
/// <remarks>
/// It exists separately from the public page so an operator who mistypes an admin URL stays inside
/// the panel instead of being dropped into the storefront, and it is anonymous for the same reason
/// as <see cref="ErrorModel"/>: a 403 raised by the panel itself must still be readable.
/// </remarks>
[AllowAnonymous]
public class StatusCodeModel : PageModel
{
    /// <summary>The status code the original request ended with.</summary>
    public int Code { get; private set; } = StatusCodes.Status404NotFound;

    /// <summary>Persian heading for the code.</summary>
    public string Title => Code switch
    {
        StatusCodes.Status400BadRequest => "درخواست نامعتبر",
        StatusCodes.Status403Forbidden => "دسترسی غیرمجاز",
        StatusCodes.Status404NotFound => "صفحه پیدا نشد",
        StatusCodes.Status405MethodNotAllowed => "روش درخواست مجاز نیست",
        _ => "خطای درخواست",
    };

    /// <summary>Persian explanation for the code.</summary>
    public string Message => Code switch
    {
        StatusCodes.Status400BadRequest => "اطلاعات ارسال‌شده کامل یا معتبر نبود.",
        StatusCodes.Status403Forbidden => "حساب شما برای این بخش مجوز ندارد.",
        StatusCodes.Status404NotFound => "نشانی واردشده وجود ندارد یا به این بخش دسترسی ندارید.",
        StatusCodes.Status405MethodNotAllowed => "این نشانی با روش ارسال‌شده پشتیبانی نمی‌شود.",
        _ => "درخواست شما انجام نشد. لطفاً دوباره تلاش کنید.",
    };

    /// <summary>Reads the status code the re-execution passed along.</summary>
    /// <param name="code">The original status code.</param>
    public void OnGet(int code = StatusCodes.Status404NotFound)
    {
        // 401 would reveal that a protected resource exists; the panel treats it as "not found".
        Code = code == StatusCodes.Status401Unauthorized ? StatusCodes.Status404NotFound : code;
    }
}

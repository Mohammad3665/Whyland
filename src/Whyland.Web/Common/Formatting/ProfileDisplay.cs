using Whyland.Domain.Model.Commerce.Common.Enums;
using Whyland.Domain.Model.Commerce.Payment.Enums;
using Whyland.Domain.Model.Identity.UserProfile.Enums;

namespace Whyland.Web.Common.Formatting;

/// <summary>
/// Turns the stored numbers of the profile pages into the labels and classes the template paints.
/// </summary>
/// <remarks>
/// Enums are stored as their numeric value and read back as <see cref="int"/> by the profile queries,
/// so the pages get Persian labels from one place instead of repeating a switch in every view.
/// </remarks>
public static class ProfileDisplay
{
    /// <summary>Persian label of a payment state.</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    public static string StatusLabel(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "موفق",
        PaymentStatus.Failed => "ناموفق",
        PaymentStatus.Cancelled => "لغو شده",
        _ => "در انتظار",
    };

    /// <summary>Invoice wording of a payment state; an invoice says «پرداخت شده» rather than «موفق».</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    public static string InvoiceStatusLabel(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "پرداخت شده",
        PaymentStatus.Failed => "ناموفق",
        PaymentStatus.Cancelled => "لغو شده",
        _ => "در انتظار پرداخت",
    };

    /// <summary>The <c>payment-status-*</c> modifier of the badge.</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    public static string StatusClass(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "payment-status-success",
        PaymentStatus.Failed or PaymentStatus.Cancelled => "payment-status-failed",
        _ => "payment-status-pending",
    };

    /// <summary>The value the status filter of the payment table groups rows by.</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    public static string StatusFilter(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "موفق",
        PaymentStatus.Failed or PaymentStatus.Cancelled => "ناموفق",
        _ => "در انتظار",
    };

    /// <summary>Persian label of the gateway a payment went through.</summary>
    /// <param name="method">The stored <see cref="PaymentMethod"/> value.</param>
    public static string GatewayLabel(int method) => (PaymentMethod)method switch
    {
        PaymentMethod.ZarinPal => "زرین‌پال",
        PaymentMethod.SnappPay => "اسنپ‌پی",
        _ => "درگاه بانکی",
    };

    /// <summary>Persian label of the gender the edit form offers.</summary>
    /// <param name="gender">The stored <see cref="Gender"/> value, when the account filled it in.</param>
    public static string GenderLabel(int? gender) => (Gender?)gender switch
    {
        Gender.Male => "مرد",
        Gender.Female => "زن",
        _ => DisplayFormat.Empty,
    };
}

using Whyland.Domain.Model.Commerce.Common.Enums;
using Whyland.Domain.Model.Commerce.Payment.Enums;
using Whyland.Domain.Model.Identity.UserProfile.Enums;

namespace Whyland.Web.Common.Formatting;

/// <summary>Turns the stored numbers of the profile pages into the labels and classes the template paints.</summary>
public static class ProfileDisplay
{
    /// <summary>Persian label of a payment state.</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    /// <returns>The Persian label of the payment state.</returns>
    public static string StatusLabel(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "موفق",
        PaymentStatus.Failed => "ناموفق",
        PaymentStatus.Cancelled => "لغو شده",
        _ => "در انتظار",
    };

    /// <summary>Invoice wording of a payment state; an invoice says «پرداخت شده» rather than «موفق».</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    /// <returns>The invoice wording of the payment state.</returns>
    public static string InvoiceStatusLabel(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "پرداخت شده",
        PaymentStatus.Failed => "ناموفق",
        PaymentStatus.Cancelled => "لغو شده",
        _ => "در انتظار پرداخت",
    };

    /// <summary>The <c>payment-status-*</c> modifier of the badge.</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    /// <returns>The badge modifier for the state.</returns>
    public static string StatusClass(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "payment-status-success",
        PaymentStatus.Failed or PaymentStatus.Cancelled => "payment-status-failed",
        _ => "payment-status-pending",
    };

    /// <summary>The value the status filter of the payment table groups rows by.</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    /// <returns>The filter value the state belongs to.</returns>
    public static string StatusFilter(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "موفق",
        PaymentStatus.Failed or PaymentStatus.Cancelled => "ناموفق",
        _ => "در انتظار",
    };

    /// <summary>Persian label of the gateway a payment went through.</summary>
    /// <param name="method">The stored <see cref="PaymentMethod"/> value.</param>
    /// <returns>The Persian label of the gateway.</returns>
    public static string GatewayLabel(int method) => (PaymentMethod)method switch
    {
        PaymentMethod.ZarinPal => "زرین‌پال",
        PaymentMethod.SnappPay => "اسنپ‌پی",
        _ => "درگاه بانکی",
    };

    /// <summary>Persian label of the gender the edit form offers.</summary>
    /// <param name="gender">The stored <see cref="Gender"/> value, when the account filled it in.</param>
    /// <returns>The Persian label of the gender.</returns>
    public static string GenderLabel(int? gender) => (Gender?)gender switch
    {
        Gender.Male => "مرد",
        Gender.Female => "زن",
        _ => DisplayFormat.Empty,
    };
}

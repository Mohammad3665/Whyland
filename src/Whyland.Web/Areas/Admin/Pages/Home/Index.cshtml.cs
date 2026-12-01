using System.Globalization;
using Whyland.Application.Features.Admin.Dashboard.Queries.GetAdminDashboard;
using Whyland.Domain.Model.Commerce.Order.Enums;
using Whyland.Shared.Dtos.Admin.Dashboard;
using Whyland.Shared.Text;
using Whyland.Web.Common.Formatting;

namespace Whyland.Web.Areas.Admin.Pages.Home;

/// <summary>
/// Admin dashboard home page rendering live database KPIs, trailing six-month Jalali revenue chart,
/// quick navigation shortcuts, and latest orders and users.
/// </summary>
/// <param name="dispatcher">CQRS dispatcher used to load dashboard metrics and feeds.</param>
/// <param name="timeProvider">Clock abstraction used to render relative registration timestamps.</param>
[HasPermission(Permissions.Dashboard.View)]
public class IndexModel(IDispatcher dispatcher, TimeProvider timeProvider) : PageModel
{
    #region Constants

    /// <summary>Threshold at which cumulative revenue switches to a compact million-Toman display.</summary>
    private const decimal OneMillion = 1_000_000m;

    /// <summary>Threshold at which cumulative revenue switches to a compact billion-Toman display.</summary>
    private const decimal OneBillion = 1_000_000_000m;

    /// <summary>Bootstrap/Metronic soft badge palette rotated across avatar placeholders.</summary>
    private static readonly string[] AccentVariants = ["primary", "info", "warning", "danger", "success"];

    #endregion

    #region Properties

    /// <summary>
    /// Loaded dashboard snapshot consumed by the Razor view.
    /// </summary>
    public AdminDashboardDto Dashboard { get; private set; } = new(
        new AdminDashboardStatsDto(0, 0, 0, 0, 0, 0, 0m, 0, 0),
        [],
        [],
        []);

    #endregion

    #region Handlers

    /// <summary>
    /// Dispatches <see cref="GetAdminDashboardQuery"/> and populates <see cref="Dashboard"/>.
    /// </summary>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>A task representing the page load operation.</returns>
    public async Task OnGetAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetAdminDashboardQuery(), ct);
        if (result.IsSuccess && result.Data is not null)
            Dashboard = result.Data;
    }

    #endregion

    #region Display helpers

    /// <summary>
    /// Formats a whole integer count with thousands grouping and Persian digits.
    /// </summary>
    /// <param name="value">Count value to format.</param>
    /// <returns>Persian-digit formatted count string.</returns>
    public static string FormatCount(int value)
        => Digits.ToPersian(value.ToString("N0", CultureInfo.InvariantCulture));

    /// <summary>
    /// Formats cumulative revenue concisely for KPI card display while keeping smaller sums exact.
    /// </summary>
    /// <param name="amount">Revenue amount in Toman.</param>
    /// <returns>Compact Persian label such as «۱۲٫۵ میلیون» or full Toman amount.</returns>
    public static string FormatCompactRevenue(decimal amount)
    {
        if (amount >= OneBillion)
        {
            var billions = amount / OneBillion;
            return $"{Digits.ToPersian(billions.ToString("0.#", CultureInfo.InvariantCulture))} میلیارد";
        }

        if (amount >= OneMillion)
        {
            var millions = amount / OneMillion;
            return $"{Digits.ToPersian(millions.ToString("0.#", CultureInfo.InvariantCulture))} میلیون";
        }

        return DisplayFormat.Toman(amount);
    }

    /// <summary>
    /// Produces the short order reference code shared with the admin orders table (<c>ORD-XXXXXXXX</c>).
    /// </summary>
    /// <param name="orderId">Unique order GUID identifier.</param>
    /// <returns>Short uppercase order reference handle.</returns>
    public static string FormatOrderNumber(Guid orderId)
        => "ORD-" + orderId.ToString("N")[..8].ToUpperInvariant();

    /// <summary>
    /// Maps an order's stored status integer to a localized Persian badge label and Metronic color modifier.
    /// </summary>
    /// <param name="statusValue">Stored numeric <see cref="OrderStatus"/> value.</param>
    /// <returns>A tuple containing the localized label and CSS badge modifier suffix.</returns>
    public static (string Label, string BadgeVariant) GetOrderStatusBadge(int statusValue) => (OrderStatus)statusValue switch
    {
        OrderStatus.Paid => ("پرداخت شده", "success"),
        OrderStatus.Pending => ("در انتظار", "warning"),
        OrderStatus.Cancelled => ("لغو شده", "dark"),
        OrderStatus.Failed => ("ناموفق", "danger"),
        _ => ("نامشخص", "secondary"),
    };

    /// <summary>
    /// Extracts the initial character of a person's display name for fallback avatar circles.
    /// </summary>
    /// <param name="fullName">Full name string.</param>
    /// <returns>Single leading character or <c>«؟»</c> when empty.</returns>
    public static string GetInitial(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "؟";

        var trimmed = fullName.Trim();
        return trimmed == DisplayFormat.Empty ? "؟" : trimmed[0].ToString();
    }

    /// <summary>
    /// Selects a consistent soft accent color modifier by list index for fallback avatar badges.
    /// </summary>
    /// <param name="index">Zero-based item index.</param>
    /// <returns>A Metronic color suffix such as <c>primary</c> or <c>info</c>.</returns>
    public static string GetAccentVariant(int index)
        => AccentVariants[Math.Abs(index) % AccentVariants.Length];

    /// <summary>
    /// Formats a historical UTC timestamp into a concise Persian relative string or Jalali date.
    /// </summary>
    /// <param name="utcTimestamp">UTC timestamp stored in the database.</param>
    /// <returns>Relative phrase (e.g. «۵ دقیقه پیش») or Jalali date when older than one week.</returns>
    public string FormatRelativeTime(DateTime utcTimestamp)
    {
        var utc = utcTimestamp.Kind == DateTimeKind.Utc
            ? utcTimestamp
            : DateTime.SpecifyKind(utcTimestamp, DateTimeKind.Utc);

        var elapsed = timeProvider.GetUtcNow().UtcDateTime - utc;
        if (elapsed.TotalMinutes < 1)
            return "لحظاتی پیش";

        if (elapsed.TotalHours < 1)
            return $"{FormatCount((int)elapsed.TotalMinutes)} دقیقه پیش";

        if (elapsed.TotalDays < 1)
            return $"{FormatCount((int)elapsed.TotalHours)} ساعت پیش";

        if (elapsed.TotalDays < 7)
            return $"{FormatCount((int)elapsed.TotalDays)} روز پیش";

        return DisplayFormat.Jalali(utc);
    }

    #endregion
}

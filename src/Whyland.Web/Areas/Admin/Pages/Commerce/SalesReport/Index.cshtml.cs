using System.Globalization;
using System.Text;
using Whyland.Application.Features.Admin.SalesReport.Queries.GetSalesReport;
using Whyland.Domain.Model.Commerce.Order.Enums;
using Whyland.Shared.Dtos.Admin.SalesReport;
using Whyland.Shared.Text;
using Whyland.Web.Common.Formatting;

namespace Whyland.Web.Areas.Admin.Pages.Commerce.SalesReport;

/// <summary>
/// Admin Sales Report page rendering date-filtered financial KPIs, Jalali revenue trends,
/// payment gateway splits, top-selling courses, coupon performance, order ledger, and CSV export.
/// </summary>
/// <remarks>
/// Protected by <see cref="Permissions.Orders.View"/> so commerce staff with order access can inspect
/// sales breakdowns without needing extra database permission seeds.
/// </remarks>
/// <param name="dispatcher">CQRS dispatcher executing <see cref="GetAdminSalesReportQuery"/>.</param>
/// <param name="authorizationService">Permission evaluator required by <see cref="AdminPageModel"/>.</param>
/// <param name="timeProvider">Clock abstraction providing the current UTC baseline for preset ranges.</param>
[HasPermission(Permissions.Orders.View)]
public sealed class SalesReportModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService,
    TimeProvider timeProvider) : AdminPageModel(authorizationService)
{
    #region Constants

    /// <summary>Preset key representing the trailing 7 calendar days.</summary>
    public const string Preset7Days = "7d";

    /// <summary>Preset key representing the trailing 30 calendar days (default view).</summary>
    public const string Preset30Days = "30d";

    /// <summary>Preset key representing the trailing 90 calendar days.</summary>
    public const string Preset90Days = "90d";

    /// <summary>Preset key representing the trailing 365 calendar days.</summary>
    public const string Preset365Days = "365d";

    /// <summary>Threshold in Toman above which revenue displays concisely in millions.</summary>
    private const decimal OneMillion = 1_000_000m;

    /// <summary>Threshold in Toman above which revenue displays concisely in billions.</summary>
    private const decimal OneBillion = 1_000_000_000m;

    /// <summary>Maximum number of order ledger rows rendered directly in HTML to keep the page fast.</summary>
    public const int MaxVisibleOrderRows = 100;

    /// <summary>Leading characters that spreadsheet applications treat as formulas unless neutralized.</summary>
    private static readonly char[] FormulaTriggerChars = ['=', '+', '-', '@', '\t', '\r'];

    #endregion

    #region Properties

    /// <summary>Loaded sales report analytics snapshot rendered by the Razor view.</summary>
    public AdminSalesReportDto Report { get; private set; } = CreateEmptyReport(DateOnly.FromDateTime(DateTime.UtcNow));

    /// <summary>Active preset identifier (<c>7d</c>, <c>30d</c>, <c>90d</c>, <c>365d</c>, or <see langword="null"/> for custom range).</summary>
    public string? ActivePreset { get; private set; } = Preset30Days;

    /// <summary>Whether non-paid orders are hidden from the detailed order ledger table and CSV export.</summary>
    public bool PaidOnly { get; private set; }

    /// <summary>ISO <c>yyyy-MM-dd</c> start date synchronized with the Jalali date picker.</summary>
    public string FromIso => Report.FromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>ISO <c>yyyy-MM-dd</c> end date synchronized with the Jalali date picker.</summary>
    public string ToIso => Report.ToDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    #endregion

    #region Handlers

    /// <summary>
    /// Loads the sales report analytics view for the requested preset or custom date bounds.
    /// </summary>
    /// <param name="preset">Optional quick range preset (<c>7d</c>, <c>30d</c>, <c>90d</c>, <c>365d</c>).</param>
    /// <param name="from">Optional custom inclusive start date formatted as <c>yyyy-MM-dd</c> or Jalali <c>yyyy/MM/dd</c>.</param>
    /// <param name="to">Optional custom inclusive end date formatted as <c>yyyy-MM-dd</c> or Jalali <c>yyyy/MM/dd</c>.</param>
    /// <param name="paidOnly">Whether to filter the order ledger and export to paid orders only.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>A task representing the page render operation.</returns>
    public async Task OnGetAsync(
        [FromQuery] string? preset,
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] bool paidOnly = false,
        CancellationToken ct = default)
    {
        var (fromDate, toDate, resolvedPreset) = ResolveDateRange(preset, from, to);
        ActivePreset = resolvedPreset;
        PaidOnly = paidOnly;

        var result = await dispatcher.Send(new GetAdminSalesReportQuery(fromDate, toDate, paidOnly), ct);
        if (result.IsSuccess && result.Data is not null)
            Report = result.Data;
        else
            Report = CreateEmptyReport(toDate) with { FromDate = fromDate };
    }

    /// <summary>
    /// Exports the matching order ledger rows as a UTF-8 BOM CSV spreadsheet compatible with Excel.
    /// </summary>
    /// <remarks>
    /// Neutralizes leading formula trigger characters before writing CSV cells to prevent CSV formula injection.
    /// </remarks>
    /// <param name="preset">Optional quick range preset (<c>7d</c>, <c>30d</c>, <c>90d</c>, <c>365d</c>).</param>
    /// <param name="from">Optional custom inclusive start date.</param>
    /// <param name="to">Optional custom inclusive end date.</param>
    /// <param name="paidOnly">Whether to export only paid orders.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Downloadable <c>.csv</c> file result.</returns>
    public async Task<IActionResult> OnGetExportCsvAsync(
        [FromQuery] string? preset,
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] bool paidOnly = false,
        CancellationToken ct = default)
    {
        var (fromDate, toDate, _) = ResolveDateRange(preset, from, to);
        var result = await dispatcher.Send(new GetAdminSalesReportQuery(fromDate, toDate, paidOnly), ct);

        if (result.IsFailure || result.Data is null)
            return RedirectToPage(new { preset, from, to, paidOnly });

        var data = result.Data;
        var sb = new StringBuilder();
        sb.AppendLine("شماره سفارش,نام مشتری,شماره تماس,تاریخ,روش پرداخت,کد تخفیف,مبلغ تخفیف (تومان),مبلغ نهایی (تومان),وضعیت");

        foreach (var order in data.Orders)
        {
            var jalaliDate = DisplayFormat.Jalali(order.OccurredAt);
            var row = string.Join(",",
                CsvCell(order.OrderNumber),
                CsvCell(order.CustomerName),
                CsvCell(order.CustomerPhone ?? "—"),
                CsvCell(jalaliDate),
                CsvCell(order.PaymentMethodLabel),
                CsvCell(order.CouponCode ?? "—"),
                order.DiscountAmount.ToString("0", CultureInfo.InvariantCulture),
                order.TotalAmount.ToString("0", CultureInfo.InvariantCulture),
                CsvCell(order.StatusLabel));

            sb.AppendLine(row);
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var payload = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, payload, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, payload, preamble.Length, body.Length);

        var fileName = $"sales-report-{data.FromDate:yyyyMMdd}-{data.ToDate:yyyyMMdd}.csv";
        return File(payload, "text/csv; charset=utf-8", fileName);
    }

    #endregion

    #region Display and formatting helpers

    /// <summary>Formats an integer count with thousands grouping and Persian numerals.</summary>
    /// <param name="value">Count value to display.</param>
    /// <returns>Persian-digit count string.</returns>
    public static string FormatCount(int value)
        => Digits.ToPersian(value.ToString("N0", CultureInfo.InvariantCulture));

    /// <summary>Formats a full Toman currency amount with thousands separators and Persian digits.</summary>
    /// <param name="amount">Currency amount in Toman.</param>
    /// <returns>Formatted Persian Toman string.</returns>
    public static string FormatToman(decimal amount)
        => DisplayFormat.Toman(decimal.Truncate(amount));

    /// <summary>Formats a currency amount with thousands separators and Persian digits without repeating the unit word.</summary>
    /// <remarks>Used inside data tables whose column header already states «(تومان)».</remarks>
    /// <param name="amount">Currency amount in Toman.</param>
    /// <returns>Formatted Persian number string without currency suffix.</returns>
    public static string FormatAmount(decimal amount)
        => Digits.ToPersian(decimal.Truncate(amount).ToString("N0", CultureInfo.InvariantCulture));

    /// <summary>Formats large Toman KPI sums concisely while retaining precision below one million.</summary>
    /// <param name="amount">Currency amount in Toman.</param>
    /// <returns>Compact label (e.g. «۲۴٫۵ میلیون») or exact Toman figure.</returns>
    public static string FormatCompactRevenue(decimal amount)
    {
        if (amount >= OneBillion)
            return $"{Digits.ToPersian((amount / OneBillion).ToString("0.#", CultureInfo.InvariantCulture))} میلیارد";

        if (amount >= OneMillion)
            return $"{Digits.ToPersian((amount / OneMillion).ToString("0.#", CultureInfo.InvariantCulture))} میلیون";

        return FormatToman(amount);
    }

    /// <summary>Formats a UTC <see cref="DateOnly"/> boundary into a Jalali display string.</summary>
    /// <param name="date">Gregorian UTC calendar date.</param>
    /// <returns>Localized Persian Jalali date label.</returns>
    public static string FormatJalaliDate(DateOnly date)
        => DisplayFormat.Jalali(date.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));

    /// <summary>Resolves the Metronic soft-badge modifier class for a numeric <see cref="OrderStatus"/> value.</summary>
    /// <param name="statusValue">Numeric integer matching <see cref="OrderStatus"/>.</param>
    /// <returns>Bootstrap/Metronic <c>badge-light-*</c> CSS class.</returns>
    public static string OrderBadgeClass(int statusValue) => (OrderStatus)statusValue switch
    {
        OrderStatus.Paid => "badge-light-success",
        OrderStatus.Pending => "badge-light-warning",
        OrderStatus.Cancelled => "badge-light-secondary",
        OrderStatus.Failed => "badge-light-danger",
        _ => "badge-light-secondary",
    };

    /// <summary>Calculates rounded percentage share safely when denominator may be zero.</summary>
    /// <param name="part">Numerator part.</param>
    /// <param name="total">Total denominator.</param>
    /// <returns>Integer percentage clamped between 0 and 100.</returns>
    public static int SharePercent(decimal part, decimal total)
    {
        if (total <= 0m || part <= 0m)
            return 0;

        var raw = (int)Math.Round((part / total) * 100m, MidpointRounding.AwayFromZero);
        return Math.Clamp(raw, 0, 100);
    }

    #endregion

    #region Private helpers

    /// <summary>
    /// Resolves query-string presets or custom ISO/Jalali dates into inclusive UTC calendar bounds.
    /// </summary>
    /// <param name="preset">Optional preset identifier.</param>
    /// <param name="rawFrom">Optional raw start date string.</param>
    /// <param name="rawTo">Optional raw end date string.</param>
    /// <returns>Normalized start date, end date, and matching preset key (or <see langword="null"/> if custom).</returns>
    private (DateOnly From, DateOnly To, string? Preset) ResolveDateRange(
        string? preset,
        string? rawFrom,
        string? rawTo)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        var normalizedPreset = preset?.Trim().ToLowerInvariant();
        if (normalizedPreset is Preset7Days or Preset30Days or Preset90Days or Preset365Days)
        {
            var spanDays = normalizedPreset switch
            {
                Preset7Days => 6,
                Preset90Days => 89,
                Preset365Days => 364,
                _ => 29
            };
            return (today.AddDays(-spanDays), today, normalizedPreset);
        }

        var parsedFrom = TryParseDateInput(rawFrom);
        var parsedTo = TryParseDateInput(rawTo);

        if (parsedFrom.HasValue || parsedTo.HasValue)
        {
            var toDate = parsedTo ?? today;
            if (toDate > today)
                toDate = today;

            var fromDate = parsedFrom ?? toDate.AddDays(-29);
            if (fromDate > toDate)
                (fromDate, toDate) = (toDate, fromDate);

            return (fromDate, toDate, null);
        }

        return (today.AddDays(-29), today, Preset30Days);
    }

    /// <summary>Parses either an ISO <c>yyyy-MM-dd</c> date or a Jalali <c>yyyy/MM/dd</c> date.</summary>
    /// <param name="raw">Raw query string value.</param>
    /// <returns>Parsed <see cref="DateOnly"/> or <see langword="null"/> when empty or invalid.</returns>
    private static DateOnly? TryParseDateInput(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var trimmed = Digits.ToLatin(raw.Trim());
        if (DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var iso))
            return iso;

        return DisplayFormat.TryParseJalali(trimmed, out var jalali) ? jalali : null;
    }

    /// <summary>Creates an empty fallback report dto used before initial load or on query errors.</summary>
    /// <param name="toDate">Reference end calendar date.</param>
    /// <returns>Empty <see cref="AdminSalesReportDto"/> snapshot.</returns>
    private static AdminSalesReportDto CreateEmptyReport(DateOnly toDate)
        => new(
            toDate.AddDays(-29),
            toDate,
            true,
            new AdminSalesReportKpiDto(0m, 0m, 0m, 0, 0, 0, 0, 0, 0m),
            [],
            [],
            [],
            [],
            []);

    /// <summary>Quotes and neutralizes a CSV text cell against Excel formula injection.</summary>
    /// <param name="value">Raw string field value.</param>
    /// <returns>RFC-4180 escaped and formula-safe CSV token.</returns>
    private static string CsvCell(string? value)
    {
        var text = value ?? string.Empty;
        var trimmedStart = text.TrimStart();
        if (trimmedStart.Length > 0 && FormulaTriggerChars.Contains(trimmedStart[0]))
            text = "'" + text;

        return $"\"{text.Replace("\"", "\"\"")}\"";
    }

    #endregion
}

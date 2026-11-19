using System.Globalization;
using Whyland.Shared.Text;

namespace Whyland.Web.Common.Formatting;

/// <summary>
/// The one place the public profile pages turn stored values into what a Persian reader expects:
/// Persian digits, a Jalali date and a price in tomans.
/// </summary>
/// <remarks>
/// Prices are stored in tomans already, so nothing is scaled here. Dates stay UTC in the database and
/// in the DTOs; only the rendering is Jalali, and the Jalali calendar is built from
/// <see cref="PersianCalendar"/> instead of a culture so it does not depend on the host's ICU data.
/// </remarks>
public static class DisplayFormat
{
    private static readonly PersianCalendar Persian = new();

    /// <summary>Jalali month names, indexed from Farvardin.</summary>
    private static readonly string[] PersianMonths =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    /// <summary>The marker the template shows for a value the account has not filled in.</summary>
    public const string Empty = "—";

    /// <summary>Formats an amount with a thousands separator and Persian digits, e.g. <c>۲۹,۰۰۰ تومان</c>.</summary>
    /// <param name="amount">Amount in tomans.</param>
    public static string Toman(decimal amount) => $"{WithSeparator(amount)} تومان";

    /// <summary>Formats a nullable amount, falling back to <see cref="Empty"/>.</summary>
    /// <param name="amount">Amount in tomans, or null when the course is free.</param>
    public static string Toman(decimal? amount) => amount is null ? Empty : Toman(amount.Value);

    /// <summary>Formats a plain count with Persian digits.</summary>
    /// <param name="value">Any whole number.</param>
    public static string Count(int value) => Digits.ToPersian(value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Formats a UTC instant as a Jalali date, e.g. <c>۱۲ شهریور ۱۴۰۴</c>.</summary>
    /// <param name="value">The instant as stored (UTC).</param>
    /// <remarks>
    /// The parts are read once and written out by hand. Formatting the date back with the
    /// <c>fa-IR</c> culture would run it through the Persian calendar a second time — ۱۴۰۵ came out
    /// as ۷۸۴ — because that culture's default calendar is Jalali too.
    /// </remarks>
    public static string Jalali(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local
            ? value.ToUniversalTime()
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);

        var year = Persian.GetYear(utc);
        var month = Persian.GetMonth(utc);
        var day = Persian.GetDayOfMonth(utc);

        return $"{Digits.ToPersian(year.ToString(CultureInfo.InvariantCulture))} {PersianMonths[month - 1]} " +
               Digits.ToPersian(day.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Formats a nullable date as a Jalali date, falling back to <see cref="Empty"/>.</summary>
    /// <param name="value">The date, or null.</param>
    public static string Jalali(DateOnly? value)
        => value is null ? Empty : Jalali(value.Value.ToDateTime(TimeOnly.MinValue));

    /// <summary>Formats the ISO form of a UTC instant, the shape <c>data-jalali-date</c> expects.</summary>
    /// <param name="value">The instant as stored (UTC).</param>
    public static string IsoDate(DateTime value)
        => DateTime.SpecifyKind(value, DateTimeKind.Utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a date the way the Jalali picker writes it into its input, <c>۱۴۰۵/۰۶/۱۵</c>, so an
    /// existing birth date is shown in the same shape the picker produces.
    /// </summary>
    /// <param name="value">The date, or null.</param>
    public static string JalaliInput(DateOnly? value)
    {
        if (value is null)
            return string.Empty;

        var date = value.Value.ToDateTime(TimeOnly.MinValue);
        return Digits.ToPersian(
            $"{Persian.GetYear(date)}/{Persian.GetMonth(date):00}/{Persian.GetDayOfMonth(date):00}");
    }

    /// <summary>
    /// Reads the Jalali text the picker leaves in the birth-date input back into a date. Persian or
    /// Latin digits and either slash are accepted, because the value is typed by hand as well.
    /// </summary>
    /// <param name="text">The text of the field; empty means "no date".</param>
    /// <param name="value">The parsed date when the method returns true; otherwise null.</param>
    /// <returns>True when the text is empty or a valid Jalali date.</returns>
    public static bool TryParseJalali(string? text, out DateOnly? value)
    {
        value = null;

        if (string.IsNullOrWhiteSpace(text))
            return true;

        var parts = Digits.ToLatin(text).Replace('-', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3)
            return false;

        if (!int.TryParse(parts[0], out var year) ||
            !int.TryParse(parts[1], out var month) ||
            !int.TryParse(parts[2], out var day))
        {
            return false;
        }

        // PersianCalendar rejects an out-of-range year by throwing, so the bounds are checked here.
        if (year is < 1 or > 9377 || month is < 1 or > 12 ||
            day < 1 || day > Persian.GetDaysInMonth(year, month))
        {
            return false;
        }

        value = DateOnly.FromDateTime(new DateTime(year, month, day, Persian));
        return true;
    }

    /// <summary>Groups a whole amount and writes it with Persian digits.</summary>
    /// <param name="amount">Amount in tomans.</param>
    private static string WithSeparator(decimal amount)
        => Digits.ToPersian(decimal.Truncate(amount).ToString("N0", CultureInfo.InvariantCulture));
}

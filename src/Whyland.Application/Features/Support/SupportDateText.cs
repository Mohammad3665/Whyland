using System.Globalization;
using Whyland.Shared.Text;

namespace Whyland.Application.Features.Support;

/// <summary>Formats UTC timestamps into Persian Jalali date-time text (Iran Standard Time, UTC+03:30) for real-time SignalR payloads and UI consistency.</summary>
public static class SupportDateText
{
    private static readonly PersianCalendar Persian = new();
    private static readonly TimeSpan IranOffset = TimeSpan.FromMinutes(210);
    private static readonly string[] Months =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    /// <summary>Formats a UTC timestamp as e.g. <c>۱۸ آذر ۱۴۰۵ - ۲۰:۴۵</c> with Persian digits.</summary>
    /// <param name="utcValue">UTC timestamp.</param>
    /// <returns>Formatted Persian date and time.</returns>
    public static string JalaliDateTime(DateTime utcValue)
    {
        var utc = utcValue.Kind == DateTimeKind.Local
            ? utcValue.ToUniversalTime()
            : DateTime.SpecifyKind(utcValue, DateTimeKind.Utc);

        var iran = utc + IranOffset;
        var year = Persian.GetYear(iran);
        var month = Persian.GetMonth(iran);
        var day = Persian.GetDayOfMonth(iran);

        var raw = string.Create(
            CultureInfo.InvariantCulture,
            $"{day} {Months[month - 1]} {year} - {iran.Hour:00}:{iran.Minute:00}");

        return Digits.ToPersian(raw);
    }
}

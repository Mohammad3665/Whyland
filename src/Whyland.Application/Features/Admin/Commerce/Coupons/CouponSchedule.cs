namespace Whyland.Application.Features.Admin.Commerce.Coupons;

/// <summary>
/// Turns the two date inputs of the coupon form into the UTC window the aggregate stores (s9.4.14).
/// </summary>
/// <remarks>
/// The browser sends a calendar day, not a moment. Taking the day as-is would end the window at
/// midnight at its start, so a coupon would expire on the very day it is meant to be usable; the
/// window therefore starts at the first instant of the day and ends at the last, in UTC.
/// </remarks>
internal static class CouponSchedule
{
    /// <summary>The first instant of the given day, as UTC.</summary>
    /// <param name="value">The date the form submitted.</param>
    public static DateTime StartUtc(DateTime value) =>
        DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);

    /// <summary>The last instant of the given day, as UTC.</summary>
    /// <param name="value">The date the form submitted.</param>
    public static DateTime EndUtc(DateTime value) =>
        DateTime.SpecifyKind(value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
}

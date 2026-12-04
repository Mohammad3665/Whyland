namespace Whyland.Application.Features.Admin.Commerce.Coupons;

/// <summary>Turns the two date inputs of the coupon form into the UTC window the aggregate stores.</summary>
internal static class CouponSchedule
{
    /// <summary>The first instant of the given day, as UTC.</summary>
    /// <param name="value">The date the form submitted.</param>
    /// <returns>The resulting timestamp.</returns>
    public static DateTime StartUtc(DateTime value) =>
        DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);

    /// <summary>The last instant of the given day, as UTC.</summary>
    /// <param name="value">The date the form submitted.</param>
    /// <returns>The resulting timestamp.</returns>
    public static DateTime EndUtc(DateTime value) =>
        DateTime.SpecifyKind(value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
}

using System.Globalization;
using Whyland.Application.Features.Profile;
using Whyland.Domain.Model.Dashboard.Repositories;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Admin.Dashboard;

using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;
using PaymentEntity = Whyland.Domain.Model.Commerce.Payment.Entities.Payment;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Infrastructure.Persistence.Repositories.Dashboard;

/// <summary>
/// Dapper-backed read repository supplying real-time KPI statistics, trailing six-month
/// Jalali sales metrics, and recent order and user feeds for the admin dashboard.
/// </summary>
/// <remarks>
/// Every statement is constructed exclusively via <see cref="DapperFluentQueryBuilder{TEntity}"/>
/// and executed inside a single <see cref="DapperSqlBatch"/> round-trip.
/// </remarks>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled PostgreSQL connections.</param>
public sealed class AdminDashboardQueryRepository(NpgsqlDataSource dataSource) : IAdminDashboardQueryRepository
{
    #region Constants

    /// <summary>Database schema name for catalog tables.</summary>
    private const string CatalogSchema = SchemaConstants.Catalog;

    /// <summary>Database schema name for commerce tables.</summary>
    private const string CommerceSchema = SchemaConstants.Commerce;

    /// <summary>Database schema name for identity tables.</summary>
    private const string IdentitySchema = SchemaConstants.Identity;

    /// <summary>Maximum number of rows rendered in the recent orders and recent users dashboard cards.</summary>
    private const int RecentItemsLimit = 5;

    /// <summary>Number of trailing Persian calendar months shown in the dashboard sales chart.</summary>
    private const int SalesChartMonths = 6;

    /// <summary>Number of days covered by the "recent activity" growth badges.</summary>
    private const int RecentWindowDays = 30;

    /// <summary>Shared Persian calendar instance used to partition paid revenue into Jalali months.</summary>
    private static readonly PersianCalendar Persian = new();

    /// <summary>Localized Persian month names ordered from Farvardin (index 0) through Esfand (index 11).</summary>
    private static readonly string[] PersianMonthNames =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    #endregion

    #region Queries

    /// <summary>
    /// Reads all KPI counters, monthly Jalali revenue points, latest orders, and latest users
    /// in a single batched database round-trip.
    /// </summary>
    /// <param name="utcNow">Current UTC timestamp used as the baseline for rolling windows and Jalali buckets.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>The populated <see cref="AdminDashboardDto"/> snapshot.</returns>
    public Task<AdminDashboardDto> GetDashboardAsync(DateTime utcNow, CancellationToken ct = default)
    {
        var normalizedNow = utcNow.Kind == DateTimeKind.Utc
            ? utcNow
            : DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);

        var recentCutoffUtc = normalizedNow.AddDays(-RecentWindowDays);
        var chartBuckets = BuildTrailingJalaliMonths(normalizedNow, SalesChartMonths);
        var firstBucket = chartBuckets[0];
        var chartStartUtc = DateTime.SpecifyKind(
            Persian.ToDateTime(firstBucket.Year, firstBucket.Month, 1, 0, 0, 0, 0).AddDays(-1),
            DateTimeKind.Utc);

        var totalUsersQuery = DapperFluentQueryBuilder<UserEntity>.Create($"{IdentitySchema}.Users")
            .ClearSelect()
            .SelectExpression("COUNT(*)::int", nameof(CountRow.Value));

        var newUsersQuery = DapperFluentQueryBuilder<UserEntity>.Create($"{IdentitySchema}.Users")
            .ClearSelect()
            .SelectExpression("COUNT(*)::int", nameof(CountRow.Value))
            .Where(x => x.CreatedAt, SqlComparisonType.GreaterThanOrEqual, recentCutoffUtc);

        var coursesQuery = DapperFluentQueryBuilder<CourseEntity>.Create($"{CatalogSchema}.Courses")
            .ClearSelect()
            .SelectExpression("COUNT(*)::int", nameof(CourseStatsRow.TotalCourses))
            .SelectExpression(
                $"""COALESCE(SUM(CASE WHEN {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.DisplayStatus))} = {(int)DisplayStatus.Published} THEN 1 ELSE 0 END), 0)::int""",
                nameof(CourseStatsRow.PublishedCoursesCount));

        var ordersQuery = DapperFluentQueryBuilder<OrderEntity>.Create($"{CommerceSchema}.Orders")
            .ClearSelect()
            .SelectExpression("COUNT(*)::int", nameof(OrderStatsRow.TotalOrders))
            .SelectExpression(
                $"""COALESCE(SUM(CASE WHEN {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Status))} = {(int)OrderStatus.Paid} THEN {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.TotalAmount))} ELSE 0 END), 0)""",
                nameof(OrderStatsRow.TotalRevenue));

        var newOrdersQuery = DapperFluentQueryBuilder<OrderEntity>.Create($"{CommerceSchema}.Orders")
            .ClearSelect()
            .SelectExpression("COUNT(*)::int", nameof(CountRow.Value))
            .Where(x => x.CreatedAt, SqlComparisonType.GreaterThanOrEqual, recentCutoffUtc);

        var paymentsQuery = DapperFluentQueryBuilder<PaymentEntity>.Create($"{CommerceSchema}.Payments")
            .ClearSelect()
            .SelectExpression(
                $"""COALESCE(SUM(CASE WHEN {DapperFluentQueryBuilder<PaymentEntity>.RootColumn(nameof(PaymentEntity.Status))} = {(int)PaymentStatus.Successful} THEN 1 ELSE 0 END), 0)::int""",
                nameof(PaymentStatsRow.SuccessfulCount))
            .SelectExpression(
                $"""COALESCE(SUM(CASE WHEN {DapperFluentQueryBuilder<PaymentEntity>.RootColumn(nameof(PaymentEntity.Status))} = {(int)PaymentStatus.Failed} THEN 1 ELSE 0 END), 0)::int""",
                nameof(PaymentStatsRow.FailedCount));

        var salesPointsQuery = DapperFluentQueryBuilder<OrderEntity>.Create($"{CommerceSchema}.Orders")
            .ClearSelect()
            .Select(x => x.TotalAmount)
            .SelectExpression(
                $"""COALESCE({DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.PaidAt))}, {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.CreatedAt))})""",
                nameof(PaidOrderPointRow.OccurredAt))
            .Where(x => x.Status, OrderStatus.Paid)
            .Where(x => x.PaidAt, SqlComparisonType.GreaterThanOrEqual, chartStartUtc);

        var latestOrdersQuery = DapperFluentQueryBuilder<OrderEntity>.Create($"{CommerceSchema}.Orders", x => x.Id)
            .LeftJoin<UserEntity>($"{IdentitySchema}.Users", o => o.UserId, u => u.Id)
            .LeftJoin<UserEntity, UserProfileEntity>($"{IdentitySchema}.UserProfiles", u => u.Id, p => p.UserId)
            .ClearSelect()
            .Select(x => x.Id)
            .SelectFrom<UserEntity>(u => u.FirstName)
            .SelectFrom<UserEntity>(u => u.LastName)
            .SelectFrom<UserEntity>(u => u.Email)
            .SelectFrom<UserProfileEntity>(p => p.Avatar)
            .Select(x => x.TotalAmount)
            .Select(x => x.Status)
            .Select(x => x.CreatedAt)
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(RecentItemsLimit);

        var latestUsersQuery = DapperFluentQueryBuilder<UserEntity>.Create($"{IdentitySchema}.Users", x => x.Id)
            .LeftJoin<UserProfileEntity>($"{IdentitySchema}.UserProfiles", u => u.Id, p => p.UserId)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.FirstName)
            .Select(x => x.LastName)
            .Select(x => x.Email)
            .Select(x => x.PhoneNumber)
            .SelectFrom<UserProfileEntity>(p => p.Avatar)
            .Select(x => x.IsActive)
            .Select(x => x.CreatedAt)
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(RecentItemsLimit);

        return DapperSqlBatch.RunAsync(
            dataSource,
            multi =>
            {
                var totalUsers = multi.ReadFirstOrDefault<CountRow>()?.Value ?? 0;
                var newUsers = multi.ReadFirstOrDefault<CountRow>()?.Value ?? 0;
                var courseStats = multi.ReadFirstOrDefault<CourseStatsRow>() ?? new CourseStatsRow(0, 0);
                var orderStats = multi.ReadFirstOrDefault<OrderStatsRow>() ?? new OrderStatsRow(0, 0m);
                var newOrders = multi.ReadFirstOrDefault<CountRow>()?.Value ?? 0;
                var paymentStats = multi.ReadFirstOrDefault<PaymentStatsRow>() ?? new PaymentStatsRow(0, 0);
                var salesPoints = multi.Read<PaidOrderPointRow>().AsList();
                var orderRows = multi.Read<LatestOrderRow>().AsList();
                var userRows = multi.Read<LatestUserRow>().AsList();

                var stats = new AdminDashboardStatsDto(
                    totalUsers,
                    newUsers,
                    courseStats.TotalCourses,
                    courseStats.PublishedCoursesCount,
                    orderStats.TotalOrders,
                    newOrders,
                    orderStats.TotalRevenue,
                    paymentStats.SuccessfulCount,
                    paymentStats.FailedCount);

                var monthlySales = AggregateMonthlySales(chartBuckets, salesPoints);

                var latestOrders = orderRows
                    .Select(row => new AdminDashboardOrderItemDto(
                        row.Id,
                        CombineName(row.FirstName, row.LastName),
                        row.Email,
                        ProfileImageStore.ToPublicUrl(row.Avatar),
                        row.TotalAmount,
                        row.Status,
                        row.CreatedAt))
                    .ToList();

                var latestUsers = userRows
                    .Select(row => new AdminDashboardUserItemDto(
                        row.Id,
                        CombineName(row.FirstName, row.LastName),
                        string.IsNullOrWhiteSpace(row.Email) ? row.PhoneNumber : row.Email,
                        ProfileImageStore.ToPublicUrl(row.Avatar),
                        row.IsActive,
                        row.CreatedAt))
                    .ToList();

                return new AdminDashboardDto(stats, monthlySales, latestOrders, latestUsers);
            },
            ct,
            totalUsersQuery,
            newUsersQuery,
            coursesQuery,
            ordersQuery,
            newOrdersQuery,
            paymentsQuery,
            salesPointsQuery,
            latestOrdersQuery,
            latestUsersQuery);
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Computes the chronological list of trailing Persian calendar (Jalali) year/month pairs ending at <paramref name="utcNow"/>.
    /// </summary>
    /// <param name="utcNow">Current UTC timestamp.</param>
    /// <param name="monthsCount">Number of months to include.</param>
    /// <returns>Chronologically ordered Jalali month descriptors.</returns>
    private static List<JalaliMonthBucket> BuildTrailingJalaliMonths(DateTime utcNow, int monthsCount)
    {
        var year = Persian.GetYear(utcNow);
        var month = Persian.GetMonth(utcNow);
        var buckets = new List<JalaliMonthBucket>(monthsCount);

        for (var i = 0; i < monthsCount; i++)
        {
            buckets.Add(new JalaliMonthBucket(year, month, PersianMonthNames[month - 1]));

            if (month == 1)
            {
                year--;
                month = 12;
            }
            else
            {
                month--;
            }
        }

        buckets.Reverse();
        return buckets;
    }

    /// <summary>
    /// Sums settled order amounts into each corresponding Jalali calendar month bucket.
    /// </summary>
    /// <param name="buckets">Ordered target Jalali months.</param>
    /// <param name="salesPoints">Paid order points retrieved from the database.</param>
    /// <returns>Monthly sales DTOs preserving chronological order.</returns>
    private static List<AdminDashboardMonthlySalesDto> AggregateMonthlySales(
        IReadOnlyList<JalaliMonthBucket> buckets,
        IReadOnlyList<PaidOrderPointRow> salesPoints)
    {
        var totalsByMonth = new Dictionary<(int Year, int Month), decimal>(buckets.Count);

        foreach (var point in salesPoints)
        {
            var utc = point.OccurredAt.Kind == DateTimeKind.Utc
                ? point.OccurredAt
                : DateTime.SpecifyKind(point.OccurredAt, DateTimeKind.Utc);

            var key = (Persian.GetYear(utc), Persian.GetMonth(utc));
            totalsByMonth[key] = totalsByMonth.GetValueOrDefault(key) + point.TotalAmount;
        }

        return buckets
            .Select(b => new AdminDashboardMonthlySalesDto(
                b.Label,
                totalsByMonth.GetValueOrDefault((b.Year, b.Month))))
            .ToList();
    }

    /// <summary>
    /// Combines first and last names cleanly, falling back to an em-dash placeholder when both are blank.
    /// </summary>
    /// <param name="firstName">Customer or user given name.</param>
    /// <param name="lastName">Customer or user family name.</param>
    /// <returns>Trimmed full name or fallback dash.</returns>
    private static string CombineName(string? firstName, string? lastName)
    {
        var combined = $"{firstName} {lastName}".Trim();
        return string.IsNullOrEmpty(combined) ? "—" : combined;
    }

    #endregion

    #region Query row records

    /// <summary>Scalar integer count projection row.</summary>
    /// <param name="Value">Aggregate count returned by PostgreSQL.</param>
    private sealed record CountRow(int Value);

    /// <summary>Aggregate course counts projection row.</summary>
    /// <param name="TotalCourses">Total non-deleted courses.</param>
    /// <param name="PublishedCoursesCount">Courses whose <c>DisplayStatus</c> is published.</param>
    private sealed record CourseStatsRow(int TotalCourses, int PublishedCoursesCount);

    /// <summary>Aggregate order count and paid revenue projection row.</summary>
    /// <param name="TotalOrders">Total non-deleted orders.</param>
    /// <param name="TotalRevenue">Total paid revenue in Toman.</param>
    private sealed record OrderStatsRow(int TotalOrders, decimal TotalRevenue);

    /// <summary>Aggregate payment outcome counters projection row.</summary>
    /// <param name="SuccessfulCount">Successful payment count.</param>
    /// <param name="FailedCount">Failed payment count.</param>
    private sealed record PaymentStatsRow(int SuccessfulCount, int FailedCount);

    /// <summary>Individual paid order point used for Jalali month bucketing.</summary>
    /// <param name="TotalAmount">Paid order amount in Toman.</param>
    /// <param name="OccurredAt">Settlement timestamp (or creation timestamp fallback).</param>
    private sealed record PaidOrderPointRow(decimal TotalAmount, DateTime OccurredAt);

    /// <summary>Recent order projection row mapped to <see cref="AdminDashboardOrderItemDto"/>.</summary>
    /// <param name="Id">Order identifier.</param>
    /// <param name="FirstName">Customer given name.</param>
    /// <param name="LastName">Customer family name.</param>
    /// <param name="Email">Customer e-mail address.</param>
    /// <param name="Avatar">Stored relative or rooted avatar path.</param>
    /// <param name="TotalAmount">Payable order total.</param>
    /// <param name="Status">Stored integer <c>OrderStatus</c>.</param>
    /// <param name="CreatedAt">Order placement UTC timestamp.</param>
    private sealed record LatestOrderRow(
        Guid Id,
        string? FirstName,
        string? LastName,
        string? Email,
        string? Avatar,
        decimal TotalAmount,
        int Status,
        DateTime CreatedAt);

    /// <summary>Recent user projection row mapped to <see cref="AdminDashboardUserItemDto"/>.</summary>
    /// <param name="Id">User identifier.</param>
    /// <param name="FirstName">User given name.</param>
    /// <param name="LastName">User family name.</param>
    /// <param name="Email">User e-mail address.</param>
    /// <param name="PhoneNumber">User phone number fallback.</param>
    /// <param name="Avatar">Stored relative or rooted avatar path.</param>
    /// <param name="IsActive">Account activation flag.</param>
    /// <param name="CreatedAt">Account creation UTC timestamp.</param>
    private sealed record LatestUserRow(
        Guid Id,
        string? FirstName,
        string? LastName,
        string? Email,
        string? PhoneNumber,
        string? Avatar,
        bool IsActive,
        DateTime CreatedAt);

    /// <summary>Internal descriptor pairing a Jalali year and month with its Persian display label.</summary>
    /// <param name="Year">Jalali year number.</param>
    /// <param name="Month">Jalali month number (1–12).</param>
    /// <param name="Label">Persian month name.</param>
    private sealed record JalaliMonthBucket(int Year, int Month, string Label);

    #endregion
}

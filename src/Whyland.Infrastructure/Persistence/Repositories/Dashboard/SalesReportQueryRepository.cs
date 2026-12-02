using System.Globalization;
using Whyland.Domain.Model.Commerce.Common.Enums;
using Whyland.Domain.Model.Commerce.Order.Enums;
using Whyland.Domain.Model.Commerce.Payment.Enums;
using Whyland.Domain.Model.Dashboard.Repositories;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Admin.SalesReport;
using Whyland.Shared.Text;

using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;
using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;
using OrderItemEntity = Whyland.Domain.Model.Commerce.OrderItem.Entities.OrderItem;
using PaymentEntity = Whyland.Domain.Model.Commerce.Payment.Entities.Payment;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Dashboard;

/// <summary>
/// Dapper-backed analytical repository powering the admin Sales Report page with date-ranged KPIs,
/// Jalali daily/monthly revenue series, course rankings, coupon impact, and gateway splits.
/// </summary>
/// <remarks>
/// Executes three fluent queries via <see cref="DapperFluentQueryBuilder{TEntity}"/> inside one
/// <see cref="DapperSqlBatch"/> round-trip over orders, paid order items, and payment attempts.
/// </remarks>
/// <param name="dataSource">Pooled <see cref="NpgsqlDataSource"/> used to open PostgreSQL connections.</param>
public sealed class SalesReportQueryRepository(NpgsqlDataSource dataSource) : ISalesReportQueryRepository
{
    #region Constants

    /// <summary>Database schema name for catalog tables.</summary>
    private const string CatalogSchema = SchemaConstants.Catalog;

    /// <summary>Database schema name for commerce tables.</summary>
    private const string CommerceSchema = SchemaConstants.Commerce;

    /// <summary>Database schema name for identity tables.</summary>
    private const string IdentitySchema = SchemaConstants.Identity;

    /// <summary>Inclusive day-span threshold switching the chart from daily Jalali buckets to monthly buckets.</summary>
    private const int DailyGranularityMaxDays = 45;

    /// <summary>Maximum number of top-performing courses and coupons included in the report.</summary>
    private const int TopRankingLimit = 10;

    /// <summary>Shared Persian calendar used to partition revenue into Jalali days or months.</summary>
    private static readonly PersianCalendar Persian = new();

    /// <summary>Localized Persian month names ordered from Farvardin (index 0) through Esfand (index 11).</summary>
    private static readonly string[] PersianMonthNames =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    /// <summary>Correlated subquery projecting the payment method of each order's latest payment attempt.</summary>
    private static readonly string LatestPaymentMethodExpression = $"""
        (SELECT pm."{nameof(PaymentEntity.PaymentMethod)}"
         FROM {CommerceSchema}."Payments" pm
         WHERE pm."{nameof(PaymentEntity.OrderId)}" = {DapperFluentQueryBuilder<OrderEntity>.RootAlias}."{nameof(OrderEntity.Id)}"
         ORDER BY pm."{nameof(PaymentEntity.CreatedAt)}" DESC, pm."{nameof(PaymentEntity.Id)}" DESC
         LIMIT 1)
        """;

    #endregion

    #region Queries

    /// <summary>
    /// Computes sales KPIs, Jalali timeline buckets, top courses, coupon performance, payment breakdown,
    /// and order rows for the inclusive date window [<paramref name="fromDate"/> .. <paramref name="toDate"/>].
    /// </summary>
    /// <remarks>
    /// Computes gross revenue as collected net revenue plus coupon discounts on paid orders so coupon impact
    /// stays transparent across multi-course checkouts.
    /// </remarks>
    /// <param name="fromDate">Inclusive start calendar date in UTC.</param>
    /// <param name="toDate">Inclusive end calendar date in UTC.</param>
    /// <param name="paidOnlyInOrderTable">When <see langword="true"/>, returns only paid orders in the detailed order ledger list.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Consolidated <see cref="AdminSalesReportDto"/> snapshot.</returns>
    public async Task<AdminSalesReportDto> GetReportAsync(
        DateOnly fromDate,
        DateOnly toDate,
        bool paidOnlyInOrderTable = false,
        CancellationToken ct = default)
    {
        var fromUtc = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtcExclusive = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var ordersQuery = BuildOrdersQuery(fromUtc, toUtcExclusive);
        var orderItemsQuery = BuildPaidOrderItemsQuery(fromUtc, toUtcExclusive);
        var paymentsQuery = BuildPaymentsQuery(fromUtc, toUtcExclusive);

        return await DapperSqlBatch.RunAsync(
            dataSource,
            multi =>
            {
                var orderRows = multi.Read<OrderReportRow>().AsList();
                var itemRows = multi.Read<OrderItemReportRow>().AsList();
                var paymentRows = multi.Read<PaymentReportRow>().AsList();

                var isDaily = (toDate.DayNumber - fromDate.DayNumber) <= DailyGranularityMaxDays;
                var kpis = ComputeKpis(orderRows);
                var timeline = isDaily
                    ? BuildDailyTimeline(fromDate, toDate, orderRows)
                    : BuildMonthlyTimeline(fromDate, toDate, orderRows);
                var topCourses = AggregateTopCourses(itemRows);
                var topCoupons = AggregateTopCoupons(orderRows);
                var paymentMethods = AggregatePaymentMethods(paymentRows);
                var orders = MapOrderRows(orderRows, paidOnlyInOrderTable);

                return new AdminSalesReportDto(
                    fromDate,
                    toDate,
                    isDaily,
                    kpis,
                    timeline,
                    topCourses,
                    topCoupons,
                    paymentMethods,
                    orders);
            },
            ct,
            ordersQuery,
            orderItemsQuery,
            paymentsQuery);
    }

    #endregion

    #region Query builders

    /// <summary>
    /// Builds the fluent query loading non-deleted orders with buyer, coupon, and latest payment method info.
    /// </summary>
    /// <param name="fromUtc">Inclusive lower UTC bound on <c>Order.CreatedAt</c>.</param>
    /// <param name="toUtcExclusive">Exclusive upper UTC bound on <c>Order.CreatedAt</c>.</param>
    /// <returns>Configured <see cref="IDapperFluentQueryBuilder"/> targeting <c>commerce.Orders</c>.</returns>
    private static IDapperFluentQueryBuilder BuildOrdersQuery(DateTime fromUtc, DateTime toUtcExclusive)
    {
        return DapperFluentQueryBuilder<OrderEntity>.Create($"{CommerceSchema}.Orders", x => x.Id)
            .LeftJoin<UserEntity>($"{IdentitySchema}.Users", o => o.UserId, u => u.Id)
            .LeftJoin<CouponEntity>($"{CommerceSchema}.Coupons", o => o.CouponId, cp => cp.Id)
            .Where(x => x.CreatedAt, SqlComparisonType.GreaterThanOrEqual, fromUtc)
            .Where(x => x.CreatedAt, SqlComparisonType.LessThan, toUtcExclusive)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.TotalAmount)
            .Select(x => x.CouponId)
            .Select(x => x.CouponDiscountAmount)
            .Select(x => x.Status)
            .Select(x => x.PaidAt)
            .Select(x => x.CreatedAt)
            .SelectFrom<UserEntity>(u => u.FirstName)
            .SelectFrom<UserEntity>(u => u.LastName)
            .SelectFrom<UserEntity>(u => u.PhoneNumber)
            .SelectFrom<CouponEntity>(cp => cp.Code, nameof(OrderReportRow.CouponCode))
            .SelectExpression(LatestPaymentMethodExpression, nameof(OrderReportRow.PaymentMethodValue))
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id);
    }

    /// <summary>
    /// Builds the fluent query loading purchased course lines belonging to non-deleted paid orders in range.
    /// </summary>
    /// <param name="fromUtc">Inclusive lower UTC bound on parent order creation timestamp.</param>
    /// <param name="toUtcExclusive">Exclusive upper UTC bound on parent order creation timestamp.</param>
    /// <returns>Configured <see cref="IDapperFluentQueryBuilder"/> targeting <c>commerce.OrderItems</c>.</returns>
    private static IDapperFluentQueryBuilder BuildPaidOrderItemsQuery(DateTime fromUtc, DateTime toUtcExclusive)
    {
        return DapperFluentQueryBuilder<OrderItemEntity>.Create($"{CommerceSchema}.OrderItems", x => x.Id)
            .Join<OrderEntity>($"{CommerceSchema}.Orders", oi => oi.OrderId, o => o.Id)
            .Join<CourseEntity>($"{CatalogSchema}.Courses", oi => oi.CourseId, c => c.Id)
            .WhereFrom<OrderEntity>(o => o.IsDeleted, false)
            .WhereFrom<OrderEntity>(o => o.Status, OrderStatus.Paid)
            .WhereFrom<OrderEntity>(o => o.CreatedAt, SqlComparisonType.GreaterThanOrEqual, fromUtc)
            .WhereFrom<OrderEntity>(o => o.CreatedAt, SqlComparisonType.LessThan, toUtcExclusive)
            .ClearSelect()
            .Select(x => x.CourseId)
            .Select(x => x.Quantity)
            .Select(x => x.TotalPrice)
            .SelectFrom<CourseEntity>(c => c.Name, nameof(OrderItemReportRow.CourseName))
            .SelectFrom<CourseEntity>(c => c.Slug, nameof(OrderItemReportRow.CourseSlug));
    }

    /// <summary>
    /// Builds the fluent query loading payment gateway attempts tied to non-deleted orders in range.
    /// </summary>
    /// <param name="fromUtc">Inclusive lower UTC bound on parent order creation timestamp.</param>
    /// <param name="toUtcExclusive">Exclusive upper UTC bound on parent order creation timestamp.</param>
    /// <returns>Configured <see cref="IDapperFluentQueryBuilder"/> targeting <c>commerce.Payments</c>.</returns>
    private static IDapperFluentQueryBuilder BuildPaymentsQuery(DateTime fromUtc, DateTime toUtcExclusive)
    {
        return DapperFluentQueryBuilder<PaymentEntity>.Create($"{CommerceSchema}.Payments", x => x.Id)
            .Join<OrderEntity>($"{CommerceSchema}.Orders", p => p.OrderId, o => o.Id)
            .WhereFrom<OrderEntity>(o => o.IsDeleted, false)
            .WhereFrom<OrderEntity>(o => o.CreatedAt, SqlComparisonType.GreaterThanOrEqual, fromUtc)
            .WhereFrom<OrderEntity>(o => o.CreatedAt, SqlComparisonType.LessThan, toUtcExclusive)
            .ClearSelect()
            .Select(x => x.PaymentMethod)
            .Select(x => x.Status)
            .Select(x => x.Amount);
    }

    #endregion

    #region Aggregation helpers

    /// <summary>
    /// Computes financial totals and status breakdown counters over all orders in the window.
    /// </summary>
    /// <param name="orderRows">Raw order rows retrieved from the database.</param>
    /// <returns>Populated <see cref="AdminSalesReportKpiDto"/> summary.</returns>
    private static AdminSalesReportKpiDto ComputeKpis(IReadOnlyList<OrderReportRow> orderRows)
    {
        decimal netRevenue = 0m;
        decimal totalDiscounts = 0m;
        var paidOrders = 0;
        var pendingOrders = 0;
        var failedOrders = 0;
        var cancelledOrders = 0;

        foreach (var row in orderRows)
        {
            switch ((OrderStatus)row.Status)
            {
                case OrderStatus.Paid:
                    paidOrders++;
                    netRevenue += row.TotalAmount;
                    totalDiscounts += row.CouponDiscountAmount;
                    break;
                case OrderStatus.Pending:
                    pendingOrders++;
                    break;
                case OrderStatus.Failed:
                    failedOrders++;
                    break;
                case OrderStatus.Cancelled:
                    cancelledOrders++;
                    break;
            }
        }

        var grossRevenue = netRevenue + totalDiscounts;
        var averageOrder = paidOrders > 0 ? decimal.Round(netRevenue / paidOrders, 0) : 0m;

        return new AdminSalesReportKpiDto(
            grossRevenue,
            totalDiscounts,
            netRevenue,
            orderRows.Count,
            paidOrders,
            pendingOrders,
            failedOrders,
            cancelledOrders,
            averageOrder);
    }

    /// <summary>
    /// Partitions paid order revenue and discounts into daily Jalali buckets across [<paramref name="fromDate"/> .. <paramref name="toDate"/>].
    /// </summary>
    /// <param name="fromDate">Inclusive start calendar date.</param>
    /// <param name="toDate">Inclusive end calendar date.</param>
    /// <param name="orderRows">Raw order rows retrieved from the database.</param>
    /// <returns>Chronologically ordered daily timeline points.</returns>
    private static List<AdminSalesReportPointDto> BuildDailyTimeline(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<OrderReportRow> orderRows)
    {
        var totalsByDay = new Dictionary<DateOnly, (decimal Revenue, decimal Discount, int Count)>();

        foreach (var row in orderRows)
        {
            if ((OrderStatus)row.Status != OrderStatus.Paid)
                continue;

            var utc = NormalizeUtc(row.PaidAt ?? row.CreatedAt);
            var day = DateOnly.FromDateTime(utc);
            var current = totalsByDay.GetValueOrDefault(day);
            totalsByDay[day] = (
                current.Revenue + row.TotalAmount,
                current.Discount + row.CouponDiscountAmount,
                current.Count + 1);
        }

        var dayCount = toDate.DayNumber - fromDate.DayNumber + 1;
        var points = new List<AdminSalesReportPointDto>(dayCount);

        for (var d = fromDate; d <= toDate; d = d.AddDays(1))
        {
            var utcMidday = d.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
            var jalaliDay = Digits.ToPersian(Persian.GetDayOfMonth(utcMidday).ToString(CultureInfo.InvariantCulture));
            var jalaliMonth = PersianMonthNames[Persian.GetMonth(utcMidday) - 1];
            var metrics = totalsByDay.GetValueOrDefault(d);

            points.Add(new AdminSalesReportPointDto(
                $"{jalaliDay} {jalaliMonth}",
                metrics.Revenue,
                metrics.Discount,
                metrics.Count));
        }

        return points;
    }

    /// <summary>
    /// Partitions paid order revenue and discounts into monthly Jalali buckets covering [<paramref name="fromDate"/> .. <paramref name="toDate"/>].
    /// </summary>
    /// <param name="fromDate">Inclusive start calendar date.</param>
    /// <param name="toDate">Inclusive end calendar date.</param>
    /// <param name="orderRows">Raw order rows retrieved from the database.</param>
    /// <returns>Chronologically ordered monthly timeline points.</returns>
    private static List<AdminSalesReportPointDto> BuildMonthlyTimeline(
        DateOnly fromDate,
        DateOnly toDate,
        IReadOnlyList<OrderReportRow> orderRows)
    {
        var totalsByMonth = new Dictionary<(int Year, int Month), (decimal Revenue, decimal Discount, int Count)>();

        foreach (var row in orderRows)
        {
            if ((OrderStatus)row.Status != OrderStatus.Paid)
                continue;

            var utc = NormalizeUtc(row.PaidAt ?? row.CreatedAt);
            var key = (Persian.GetYear(utc), Persian.GetMonth(utc));
            var current = totalsByMonth.GetValueOrDefault(key);
            totalsByMonth[key] = (
                current.Revenue + row.TotalAmount,
                current.Discount + row.CouponDiscountAmount,
                current.Count + 1);
        }

        var startUtc = fromDate.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
        var endUtc = toDate.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc);
        var startYear = Persian.GetYear(startUtc);
        var startMonth = Persian.GetMonth(startUtc);
        var endYear = Persian.GetYear(endUtc);
        var endMonth = Persian.GetMonth(endUtc);
        var includeYearLabel = startYear != endYear;

        var points = new List<AdminSalesReportPointDto>();
        var y = startYear;
        var m = startMonth;

        while (y < endYear || (y == endYear && m <= endMonth))
        {
            var monthName = PersianMonthNames[m - 1];
            var label = includeYearLabel
                ? $"{monthName} {Digits.ToPersian(y.ToString(CultureInfo.InvariantCulture))}"
                : monthName;

            var metrics = totalsByMonth.GetValueOrDefault((y, m));
            points.Add(new AdminSalesReportPointDto(label, metrics.Revenue, metrics.Discount, metrics.Count));

            if (m == 12)
            {
                y++;
                m = 1;
            }
            else
            {
                m++;
            }
        }

        return points;
    }

    /// <summary>
    /// Aggregates paid course line items into a top-performing courses ranking.
    /// </summary>
    /// <param name="itemRows">Purchased line rows joined from paid orders.</param>
    /// <returns>Top courses ordered by gross item revenue descending.</returns>
    private static List<AdminSalesReportCourseDto> AggregateTopCourses(IReadOnlyList<OrderItemReportRow> itemRows)
    {
        return itemRows
            .GroupBy(x => (x.CourseId, x.CourseName, x.CourseSlug))
            .Select(g => new AdminSalesReportCourseDto(
                g.Key.CourseId,
                g.Key.CourseName,
                g.Key.CourseSlug,
                g.Sum(item => item.Quantity),
                g.Sum(item => item.TotalPrice)))
            .OrderByDescending(c => c.TotalRevenue)
            .ThenByDescending(c => c.UnitsSold)
            .Take(TopRankingLimit)
            .ToList();
    }

    /// <summary>
    /// Aggregates promotional coupon usage and attributed revenue across paid orders.
    /// </summary>
    /// <param name="orderRows">Raw order rows retrieved from the database.</param>
    /// <returns>Top redeemed coupons ordered by usage count and total discount granted.</returns>
    private static List<AdminSalesReportCouponDto> AggregateTopCoupons(IReadOnlyList<OrderReportRow> orderRows)
    {
        return orderRows
            .Where(x => (OrderStatus)x.Status == OrderStatus.Paid && !string.IsNullOrWhiteSpace(x.CouponCode))
            .GroupBy(x => (x.CouponId, Code: x.CouponCode!.Trim().ToUpperInvariant()))
            .Select(g => new AdminSalesReportCouponDto(
                g.Key.CouponId,
                g.Key.Code,
                g.Count(),
                g.Sum(o => o.CouponDiscountAmount),
                g.Sum(o => o.TotalAmount)))
            .OrderByDescending(c => c.UsesCount)
            .ThenByDescending(c => c.TotalDiscount)
            .Take(TopRankingLimit)
            .ToList();
    }

    /// <summary>
    /// Summarizes payment attempts and settled totals grouped by <see cref="PaymentMethod"/>.
    /// </summary>
    /// <param name="paymentRows">Payment attempt rows in the selected date window.</param>
    /// <returns>Per-gateway summaries ordered by settled revenue descending.</returns>
    private static List<AdminSalesReportPaymentMethodDto> AggregatePaymentMethods(IReadOnlyList<PaymentReportRow> paymentRows)
    {
        var grouped = paymentRows
            .GroupBy(x => x.PaymentMethod)
            .ToDictionary(g => g.Key, g => g.ToList());

        return Enum.GetValues<PaymentMethod>()
            .Select(method =>
            {
                var rows = grouped.GetValueOrDefault((int)method);
                var successCount = rows?.Count(r => (PaymentStatus)r.Status == PaymentStatus.Successful) ?? 0;
                var failedCount = rows?.Count(r => (PaymentStatus)r.Status == PaymentStatus.Failed) ?? 0;
                var settledAmount = rows?
                    .Where(r => (PaymentStatus)r.Status == PaymentStatus.Successful)
                    .Sum(r => r.Amount) ?? 0m;

                return new AdminSalesReportPaymentMethodDto(
                    (int)method,
                    PaymentMethodLabel((int)method),
                    successCount,
                    failedCount,
                    settledAmount);
            })
            .OrderByDescending(x => x.TotalAmount)
            .ThenByDescending(x => x.SuccessfulCount)
            .ToList();
    }

    /// <summary>
    /// Projects raw database order rows into presentation-ready ledger DTOs.
    /// </summary>
    /// <param name="orderRows">Raw order rows ordered newest first.</param>
    /// <param name="paidOnly">When <see langword="true"/>, omits non-paid orders from the returned ledger list.</param>
    /// <returns>Filtered list of <see cref="AdminSalesReportOrderRowDto"/> items.</returns>
    private static List<AdminSalesReportOrderRowDto> MapOrderRows(
        IReadOnlyList<OrderReportRow> orderRows,
        bool paidOnly)
    {
        var source = paidOnly
            ? orderRows.Where(x => (OrderStatus)x.Status == OrderStatus.Paid)
            : orderRows;

        return source
            .Select(row => new AdminSalesReportOrderRowDto(
                row.Id,
                $"ORD-{row.Id.ToString("N")[..8].ToUpperInvariant()}",
                CombineName(row.FirstName, row.LastName),
                string.IsNullOrWhiteSpace(row.PhoneNumber) ? null : row.PhoneNumber.Trim(),
                row.PaymentMethodValue is { } pm ? PaymentMethodLabel(pm) : "—",
                string.IsNullOrWhiteSpace(row.CouponCode) ? null : row.CouponCode.Trim(),
                row.CouponDiscountAmount,
                row.TotalAmount,
                NormalizeUtc(row.PaidAt ?? row.CreatedAt),
                row.Status,
                OrderStatusLabel(row.Status)))
            .ToList();
    }

    /// <summary>Ensures a database timestamp carries explicit UTC kind before Jalali or date conversion.</summary>
    /// <param name="timestamp">Timestamp read from PostgreSQL.</param>
    /// <returns>UTC-kind <see cref="DateTime"/>.</returns>
    private static DateTime NormalizeUtc(DateTime timestamp)
        => timestamp.Kind == DateTimeKind.Utc
            ? timestamp
            : DateTime.SpecifyKind(timestamp, DateTimeKind.Utc);

    /// <summary>Combines given and family names with an em-dash fallback when blank.</summary>
    /// <param name="firstName">Customer given name.</param>
    /// <param name="lastName">Customer family name.</param>
    /// <returns>Trimmed display name or «—».</returns>
    private static string CombineName(string? firstName, string? lastName)
    {
        var combined = $"{firstName} {lastName}".Trim();
        return string.IsNullOrEmpty(combined) ? "—" : combined;
    }

    /// <summary>Translates a numeric <see cref="PaymentMethod"/> value to its Persian gateway label.</summary>
    /// <param name="methodValue">Stored integer payment method value.</param>
    /// <returns>Localized Persian gateway name.</returns>
    private static string PaymentMethodLabel(int methodValue) => (PaymentMethod)methodValue switch
    {
        PaymentMethod.BankGateway => "درگاه بانکی مستقیم",
        PaymentMethod.ZarinPal => "زرین‌پال",
        PaymentMethod.SnappPay => "اسنپ‌پی",
        _ => "نامشخص",
    };

    /// <summary>Translates a numeric <see cref="OrderStatus"/> value to its Persian badge label.</summary>
    /// <param name="statusValue">Stored integer order status value.</param>
    /// <returns>Localized Persian status text.</returns>
    private static string OrderStatusLabel(int statusValue) => (OrderStatus)statusValue switch
    {
        OrderStatus.Paid => "پرداخت‌شده",
        OrderStatus.Pending => "در انتظار پرداخت",
        OrderStatus.Cancelled => "لغوشده",
        OrderStatus.Failed => "ناموفق",
        _ => "نامشخص",
    };

    #endregion

    #region Internal projection rows

    /// <summary>Order projection row read from the batched sales report query.</summary>
    /// <param name="Id">Order identifier.</param>
    /// <param name="TotalAmount">Net payable order total after coupons in Toman.</param>
    /// <param name="CouponId">Applied coupon identifier, if any.</param>
    /// <param name="CouponDiscountAmount">Discount deducted by coupon in Toman.</param>
    /// <param name="Status">Raw integer <see cref="OrderStatus"/> value.</param>
    /// <param name="PaidAt">Payment completion UTC timestamp.</param>
    /// <param name="CreatedAt">Order placement UTC timestamp.</param>
    /// <param name="FirstName">Buyer given name.</param>
    /// <param name="LastName">Buyer family name.</param>
    /// <param name="PhoneNumber">Buyer mobile number.</param>
    /// <param name="CouponCode">Applied coupon code text, if any.</param>
    /// <param name="PaymentMethodValue">Latest payment attempt's <see cref="PaymentMethod"/> value, if any.</param>
    private sealed record OrderReportRow(
        Guid Id,
        decimal TotalAmount,
        Guid? CouponId,
        decimal CouponDiscountAmount,
        int Status,
        DateTime? PaidAt,
        DateTime CreatedAt,
        string? FirstName,
        string? LastName,
        string? PhoneNumber,
        string? CouponCode,
        int? PaymentMethodValue);

    /// <summary>Purchased course line projection row joined with paid order headers.</summary>
    /// <param name="CourseId">Purchased course identifier.</param>
    /// <param name="Quantity">Seat count on the order line.</param>
    /// <param name="TotalPrice">Frozen line total price before order coupons.</param>
    /// <param name="CourseName">Course display title.</param>
    /// <param name="CourseSlug">Course URL slug.</param>
    private sealed record OrderItemReportRow(
        long CourseId,
        int Quantity,
        decimal TotalPrice,
        string CourseName,
        string CourseSlug);

    /// <summary>Payment attempt projection row read for gateway performance aggregation.</summary>
    /// <param name="PaymentMethod">Raw integer <see cref="PaymentMethod"/> value.</param>
    /// <param name="Status">Raw integer <see cref="PaymentStatus"/> value.</param>
    /// <param name="Amount">Attempted payment amount in Toman.</param>
    private sealed record PaymentReportRow(
        int PaymentMethod,
        int Status,
        decimal Amount);

    #endregion
}

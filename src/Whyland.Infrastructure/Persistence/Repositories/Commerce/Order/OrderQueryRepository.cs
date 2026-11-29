using Whyland.Domain.Model.Commerce.Order.Repositories;
using Whyland.Infrastructure.Persistence.Extensions;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Commerce.Admin.Orders;
using Whyland.Shared.Filters;

using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;
using OrderItemEntity = Whyland.Domain.Model.Commerce.OrderItem.Entities.OrderItem;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Order;

/// <summary>
/// Dapper-backed read side of the order administration pages (s7.1, s7.2).
/// </summary>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class OrderQueryRepository(NpgsqlDataSource dataSource) : IOrderQueryRepository
{
    private const string commerce = SchemaConstants.Commerce;
    private const string catalog = SchemaConstants.Catalog;
    private const string identity = SchemaConstants.Identity;

    #region List

    /// <summary>The gateway of the order's latest attempt, read as one cell.</summary>
    private const string PaymentMethodColumn = """
        (SELECT pm."PaymentMethod" FROM commerce."Payments" pm
         WHERE pm."OrderId" = o."Id"
         ORDER BY pm."CreatedAt" DESC, pm."Id" DESC LIMIT 1)
        """;

    /// <summary>The state of the order's latest attempt, read as one cell.</summary>
    private const string PaymentStatusColumn = """
        (SELECT pm."Status" FROM commerce."Payments" pm
         WHERE pm."OrderId" = o."Id"
         ORDER BY pm."CreatedAt" DESC, pm."Id" DESC LIMIT 1)
        """;

    /// <summary>The reference the gateway returned for the latest attempt, read as one cell.</summary>
    private const string TrackingNumberColumn = """
        (SELECT pm."TrackingNumber" FROM commerce."Payments" pm
         WHERE pm."OrderId" = o."Id"
         ORDER BY pm."CreatedAt" DESC, pm."Id" DESC LIMIT 1)
        """;

    private const string CustomerNameColumn = """u."FirstName" || ' ' || u."LastName" """;

    /// <summary>
    /// The order table with the buyer, the coupon code and the latest attempt. The payment columns are
    /// correlated subqueries rather than a join: an order has many attempts and the row must stay one,
    /// because the table engine has no distinct to undo a multiplication.
    /// </summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {commerce}."Orders" o
            LEFT JOIN {identity}."Users" u ON u."Id" = o."UserId"
            LEFT JOIN {commerce}."Coupons" cp ON cp."Id" = o."CouponId"
            """,
        baseWhere: """o."IsDeleted" = FALSE""",
        defaultOrder: """o."CreatedAt" DESC, o."Id" DESC""",
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<OrderEntity>("o", ["IsDeleted", "DeletedAt", "DeletedBy"]),
            [
                ("CustomerName", CustomerNameColumn, typeof(string)),
                ("CouponCode", """cp."Code" """, typeof(string)),
                // Typed as the enums, not as int: the generic picker offers their names, and the
                // shared condition writer converts a name to the number the column stores.
                ("PaymentMethod", PaymentMethodColumn, typeof(PaymentMethod)),
                ("PaymentStatus", PaymentStatusColumn, typeof(PaymentStatus)),
                ("TrackingNumber", TrackingNumberColumn, typeof(string)),
            ]),
        searchColumns: ["CustomerName", "CouponCode", "TrackingNumber"]);

    /// <inheritdoc />
    public Task<DataTableResult<AdminOrderListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<AdminOrderListItemDto>(dataSource, filter, conditions, ct);

    #endregion

    #region Details

    /// <summary>The coupon code behind the order's coupon reference, read as one cell.</summary>
    private static readonly string CouponCodeColumn = $"""
        (SELECT cp."Code" FROM {commerce}."Coupons" cp
         WHERE cp."Id" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.CouponId))})
        """;

    /// <summary>The gateway of the order's latest attempt, read on the builder's root alias.</summary>
    private static readonly string DetailsPaymentMethodColumn = $"""
        (SELECT pm."PaymentMethod" FROM {commerce}."Payments" pm
         WHERE pm."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
         ORDER BY pm."CreatedAt" DESC, pm."Id" DESC LIMIT 1)
        """;

    private static readonly string DetailsPaymentStatusColumn = $"""
        (SELECT pm."Status" FROM {commerce}."Payments" pm
         WHERE pm."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
         ORDER BY pm."CreatedAt" DESC, pm."Id" DESC LIMIT 1)
        """;

    private static readonly string PaymentAmountColumn = $"""
        (SELECT pm."Amount" FROM {commerce}."Payments" pm
         WHERE pm."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
         ORDER BY pm."CreatedAt" DESC, pm."Id" DESC LIMIT 1)
        """;

    private static readonly string DetailsTrackingNumberColumn = $"""
        (SELECT pm."TrackingNumber" FROM {commerce}."Payments" pm
         WHERE pm."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
         ORDER BY pm."CreatedAt" DESC, pm."Id" DESC LIMIT 1)
        """;

    /// <inheritdoc />
    public async Task<AdminOrderDetailsDto?> GetDetailsAsync(OrderId id, CancellationToken ct = default)
    {
        var header = await DapperFluentQueryBuilder<OrderEntity>.Create($"{commerce}.Orders", x => x.Id)
            .Where(x => x.Id, id.Value)
            .Join<UserEntity>($"{identity}.Users", x => x.UserId, u => u.Id, "u")
            .Builder
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Status)
            .Select(x => x.TotalAmount)
            .Select(x => x.CouponDiscountAmount)
            .Select(x => x.CreatedAt)
            .Select(x => x.PaidAt)
            .Select(x => x.ExpiresAt)
            .SelectExpression(CustomerNameColumn, nameof(AdminOrderDetailsDto.CustomerName))
            .SelectExpression("""u."PhoneNumber" """, nameof(AdminOrderDetailsDto.CustomerPhone))
            .SelectExpression("""u."Email" """, nameof(AdminOrderDetailsDto.CustomerEmail))
            .SelectExpression(CouponCodeColumn, nameof(AdminOrderDetailsDto.CouponCode))
            .SelectExpression(DetailsPaymentMethodColumn, nameof(AdminOrderDetailsDto.PaymentMethod))
            .SelectExpression(DetailsPaymentStatusColumn, nameof(AdminOrderDetailsDto.PaymentStatus))
            .SelectExpression(PaymentAmountColumn, nameof(AdminOrderDetailsDto.PaymentAmount))
            .SelectExpression(DetailsTrackingNumberColumn, nameof(AdminOrderDetailsDto.TrackingNumber))
            .Limit(1)
            .GetFirstOrDefaultAsync<OrderDetailsRow>(dataSource, ct);

        if (header is null)
            return null;

        // The course name is read from the catalogue as it is now: a line keeps the money it was bought
        // at, and the modal still needs something to name it with.
        var itemsQuery = DapperFluentQueryBuilder<OrderItemEntity>.Create($"{commerce}.OrderItems", x => x.OrderId)
            .Where(x => x.OrderId, id.Value)
            .ClearSelect();

        itemsQuery.Join<OrderItemEntity, CourseEntity>(
            $"{catalog}.Courses",
            x => x.CourseId,
            c => c.Id,
            "c1");

        var items = await itemsQuery
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.CourseId)),
                nameof(AdminOrderItemDto.CourseId))
            .SelectFrom<CourseEntity>(c => c.Name, nameof(AdminOrderItemDto.Name))
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.Quantity)),
                nameof(AdminOrderItemDto.Quantity))
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.UnitPrice)),
                nameof(AdminOrderItemDto.UnitPrice))
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.TotalPrice)),
                nameof(AdminOrderItemDto.TotalPrice))
            .OrderBy(x => x.Id)
            .GetAllAsync<AdminOrderItemDto>(dataSource, ct);

        return new AdminOrderDetailsDto(
            header.Id,
            header.CustomerName,
            header.CustomerPhone,
            header.CustomerEmail,
            header.Status,
            header.TotalAmount,
            header.CouponCode,
            header.CouponDiscountAmount,
            header.CreatedAt,
            header.PaidAt,
            header.ExpiresAt,
            header.PaymentMethod,
            header.PaymentStatus,
            header.PaymentAmount,
            header.TrackingNumber,
            items);
    }

    /// <summary>One row of the order header, matching the aliases the statement selects.</summary>
    private sealed record OrderDetailsRow(
        Guid Id,
        int Status,
        decimal TotalAmount,
        decimal CouponDiscountAmount,
        DateTime CreatedAt,
        DateTime? PaidAt,
        DateTime? ExpiresAt,
        string? CustomerName,
        string? CustomerPhone,
        string? CustomerEmail,
        string? CouponCode,
        int? PaymentMethod,
        int? PaymentStatus,
        decimal? PaymentAmount,
        string? TrackingNumber);

    #endregion
}

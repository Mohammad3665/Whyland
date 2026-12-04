using Whyland.Domain.Model.Commerce.Checkout.Repositories;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Commerce.Checkout;
using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using OrderEntity = Whyland.Domain.Model.Commerce.Order.Entities.Order;
using OrderItemEntity = Whyland.Domain.Model.Commerce.OrderItem.Entities.OrderItem;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Checkout;

/// <summary>Dapper-backed read side of the checkout: the customer an order is stamped with and the order summary the result page renders.</summary>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class CheckoutQueryRepository(NpgsqlDataSource dataSource) : ICheckoutQueryRepository
{
    #region Fields
    private const string commerce = SchemaConstants.Commerce;
    private const string catalog = SchemaConstants.Catalog;
    private const string identity = SchemaConstants.Identity;
    #endregion

    /// <summary>The coupon code behind the order's coupon reference, read as one cell.</summary>
    private static readonly string CouponCodeColumn = $"""
        (SELECT cp."Code" FROM {commerce}."Coupons" cp
         WHERE cp."Id" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.CouponId))})
        """;

    /// <summary>The gateway of the order's latest attempt, read as one cell.</summary>
    private static readonly string PaymentMethodColumn = $"""
        (SELECT pm."PaymentMethod" FROM {commerce}."Payments" pm
         WHERE pm."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
         ORDER BY pm."CreatedAt" DESC LIMIT 1)
        """;

    /// <summary>The state of the order's latest attempt, read as one cell.</summary>
    private static readonly string PaymentStatusColumn = $"""
        (SELECT pm."Status" FROM {commerce}."Payments" pm
         WHERE pm."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
         ORDER BY pm."CreatedAt" DESC LIMIT 1)
        """;

    /// <summary>The reference the gateway returned for the latest attempt, read as one cell.</summary>
    private static readonly string TrackingNumberColumn = $"""
        (SELECT pm."TrackingNumber" FROM {commerce}."Payments" pm
         WHERE pm."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
         ORDER BY pm."CreatedAt" DESC LIMIT 1)
        """;

    /// <summary>The invoice issued for the order, read as one cell so the page can link to it.</summary>
    private static readonly string InvoiceIdColumn = $"""
        (SELECT iv."Id" FROM {commerce}."Invoices" iv
         WHERE iv."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
           AND iv."IsDeleted" = FALSE LIMIT 1)
        """;

    /// <summary>The number of the invoice issued for the order, read as one cell.</summary>
    private static readonly string InvoiceNumberColumn = $"""
        (SELECT iv."InvoiceNumber" FROM {commerce}."Invoices" iv
         WHERE iv."OrderId" = {DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Id))}
           AND iv."IsDeleted" = FALSE LIMIT 1)
        """;

    /// <inheritdoc />
    public Task<CheckoutCustomerDto?> GetCustomerAsync(UserId userId, CancellationToken ct = default) =>
        DapperFluentQueryBuilder<User>.Create($"{identity}.Users", x => x.Id)
            .Where(x => x.Id, userId.Value)
            .ClearSelect()
            .SelectExpression(
                $"TRIM({DapperFluentQueryBuilder<User>.RootColumn(nameof(User.FirstName))} || ' ' || "
                + $"{DapperFluentQueryBuilder<User>.RootColumn(nameof(User.LastName))})",
                nameof(CheckoutCustomerDto.FullName))
            .SelectExpression(
                DapperFluentQueryBuilder<User>.RootColumn(nameof(User.PhoneNumber)),
                nameof(CheckoutCustomerDto.PhoneNumber))
            .SelectExpression(
                DapperFluentQueryBuilder<User>.RootColumn(nameof(User.Email)),
                nameof(CheckoutCustomerDto.Email))
            .Limit(1)
            .GetFirstOrDefaultAsync<CheckoutCustomerDto>(dataSource, ct);

    /// <inheritdoc />
    public Task<CheckoutCustomerFieldsDto?> GetCustomerFieldsAsync(
        UserId userId,
        CancellationToken ct = default) =>
        DapperFluentQueryBuilder<User>.Create($"{identity}.Users", x => x.Id)
            .Where(x => x.Id, userId.Value)
            .ClearSelect()
            .SelectExpression(
                DapperFluentQueryBuilder<User>.RootColumn(nameof(User.FirstName)),
                nameof(CheckoutCustomerFieldsDto.FirstName))
            .SelectExpression(
                DapperFluentQueryBuilder<User>.RootColumn(nameof(User.LastName)),
                nameof(CheckoutCustomerFieldsDto.LastName))
            .SelectExpression(
                DapperFluentQueryBuilder<User>.RootColumn(nameof(User.PhoneNumber)),
                nameof(CheckoutCustomerFieldsDto.PhoneNumber))
            .SelectExpression(
                DapperFluentQueryBuilder<User>.RootColumn(nameof(User.Email)),
                nameof(CheckoutCustomerFieldsDto.Email))
            .Limit(1)
            .GetFirstOrDefaultAsync<CheckoutCustomerFieldsDto>(dataSource, ct);

    /// <inheritdoc />
    public async Task<OrderSummaryDto?> GetOrderSummaryAsync(
        UserId userId,
        OrderId orderId,
        CancellationToken ct = default)
    {
        // The account id is part of the condition, so an order that belongs to someone else reads nothing.
        var header = await DapperFluentQueryBuilder<OrderEntity>.Create($"{commerce}.Orders", x => x.Id)
            .Where(x => x.Id, orderId.Value)
            .Where(x => x.UserId, userId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .SelectExpression(
                DapperFluentQueryBuilder<OrderEntity>.RootColumn(nameof(OrderEntity.Status)),
                nameof(OrderHeaderRow.Status))
            .Select(x => x.TotalAmount)
            .SelectExpression(CouponCodeColumn, nameof(OrderHeaderRow.CouponCode))
            .Select(x => x.CouponDiscountAmount)
            .Select(x => x.CreatedAt)
            .SelectExpression(PaymentMethodColumn, nameof(OrderHeaderRow.PaymentMethod))
            .SelectExpression(PaymentStatusColumn, nameof(OrderHeaderRow.PaymentStatus))
            .SelectExpression(TrackingNumberColumn, nameof(OrderHeaderRow.TrackingNumber))
            .SelectExpression(InvoiceIdColumn, nameof(OrderHeaderRow.InvoiceId))
            .SelectExpression(InvoiceNumberColumn, nameof(OrderHeaderRow.InvoiceNumber))
            .Limit(1)
            .GetFirstOrDefaultAsync<OrderHeaderRow>(dataSource, ct);

        if (header is null)
            return null;

        // The course name and slug are read from the catalog as they are now: an order line keeps the
        // money it was bought at, and the summary still needs something to link back to.
        var linesQuery = DapperFluentQueryBuilder<OrderItemEntity>.Create($"{commerce}.OrderItems", x => x.OrderId)
            .Where(x => x.OrderId, orderId.Value)
            .ClearSelect();

        linesQuery.Join<OrderItemEntity, CourseEntity>(
            $"{catalog}.Courses",
            x => x.CourseId,
            c => c.Id,
            "c1");

        var lines = await linesQuery
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.CourseId)),
                nameof(OrderSummaryLineDto.CourseId))
            .SelectFrom<CourseEntity>(c => c.Name, nameof(OrderSummaryLineDto.Name))
            .SelectFrom<CourseEntity>(c => c.Slug, nameof(OrderSummaryLineDto.Slug))
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.Quantity)),
                nameof(OrderSummaryLineDto.Quantity))
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.UnitPrice)),
                nameof(OrderSummaryLineDto.UnitPrice))
            .SelectExpression(
                DapperFluentQueryBuilder<OrderItemEntity>.RootColumn(nameof(OrderItemEntity.TotalPrice)),
                nameof(OrderSummaryLineDto.TotalPrice))
            .SelectFrom<CourseEntity>(c => c.Price, nameof(OrderSummaryLineDto.ListPrice))
            .OrderBy(x => x.Id)
            .GetAllAsync<OrderSummaryLineDto>(dataSource, ct);

        return new OrderSummaryDto(
            header.Id,
            header.Status,
            header.TotalAmount,
            header.CouponCode,
            header.CouponDiscountAmount,
            header.CreatedAt,
            header.PaymentMethod,
            header.PaymentStatus,
            header.TrackingNumber,
            header.InvoiceId,
            header.InvoiceNumber,
            lines);
    }

    /// <summary>One row of the order header, matching the aliases the statement selects.</summary>
    private sealed record OrderHeaderRow(
        Guid Id,
        int Status,
        decimal TotalAmount,
        string? CouponCode,
        decimal CouponDiscountAmount,
        DateTime CreatedAt,
        int? PaymentMethod,
        int? PaymentStatus,
        string? TrackingNumber,
        Guid? InvoiceId,
        string? InvoiceNumber);
}

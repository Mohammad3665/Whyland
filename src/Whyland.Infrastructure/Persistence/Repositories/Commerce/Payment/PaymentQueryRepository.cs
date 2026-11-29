using Whyland.Domain.Model.Commerce.Payment.Repositories;
using Whyland.Infrastructure.Persistence.Extensions;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Commerce.Admin.Payments;
using Whyland.Shared.Filters;

using PaymentEntity = Whyland.Domain.Model.Commerce.Payment.Entities.Payment;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Payment;

/// <summary>
/// Dapper-backed read side of the payment administration page (s8.1, s8.2).
/// </summary>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class PaymentQueryRepository(NpgsqlDataSource dataSource) : IPaymentQueryRepository
{
    private const string commerce = SchemaConstants.Commerce;
    private const string identity = SchemaConstants.Identity;

    private const string CustomerNameColumn = """u."FirstName" || ' ' || u."LastName" """;

    /// <summary>
    /// The attempts with their order and buyer. The order columns are read from the joined row, so the
    /// details modal needs no second request; every attempt belongs to exactly one order, so the join
    /// keeps the row count.
    /// </summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {commerce}."Payments" p
            JOIN {commerce}."Orders" o ON o."Id" = p."OrderId"
            LEFT JOIN {identity}."Users" u ON u."Id" = o."UserId"
            """,
        baseWhere: "TRUE",
        defaultOrder: """p."CreatedAt" DESC, p."Id" DESC""",
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<PaymentEntity>("p"),
            [
                ("CustomerName", CustomerNameColumn, typeof(string)),
                // Typed as the enum so the picker's name value converts to the stored number.
                ("OrderStatus", """o."Status" """, typeof(OrderStatus)),
                ("OrderTotalAmount", """o."TotalAmount" """, typeof(decimal)),
                ("OrderCreatedAt", """o."CreatedAt" """, typeof(DateTime)),
            ]),
        searchColumns: ["CustomerName", "TrackingNumber"]);

    /// <inheritdoc />
    public Task<DataTableResult<AdminPaymentListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<AdminPaymentListItemDto>(dataSource, filter, conditions, ct);
}

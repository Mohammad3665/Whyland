using Whyland.Domain.Model.Commerce.Invoice.Repositories;
using Whyland.Infrastructure.Persistence.Extensions;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Commerce.Admin.Invoices;
using Whyland.Shared.Filters;

using InvoiceEntity = Whyland.Domain.Model.Commerce.Invoice.Entities.Invoice;
using InvoiceItemEntity = Whyland.Domain.Model.Commerce.InvoiceItem.Entities.InvoiceItem;

namespace Whyland.Infrastructure.Persistence.Repositories.Commerce.Invoice;

/// <summary>
/// Dapper-backed read side of the invoice administration page (s8.3, s8.4).
/// </summary>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class InvoiceQueryRepository(NpgsqlDataSource dataSource) : IInvoiceQueryRepository
{
    private const string commerce = SchemaConstants.Commerce;

    /// <summary>How many course lines the invoice carries, read as one cell.</summary>
    private static readonly string ItemCountColumn = $"""
        (SELECT count(*)::int FROM {commerce}."InvoiceItems" ii WHERE ii."InvoiceId" = i."Id")
        """;

    /// <summary>
    /// The invoices table. Soft-deleted rows are read nowhere on this page, so the base predicate
    /// keeps them out of the list and out of every count the table reports.
    /// </summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {commerce}."Invoices" i
            """,
        baseWhere: """i."IsDeleted" = FALSE""",
        defaultOrder: """i."InvoiceDate" DESC, i."Id" DESC""",
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<InvoiceEntity>("i", ["IsDeleted", "DeletedAt", "DeletedBy"]),
            [
                ("ItemCount", ItemCountColumn, typeof(int)),
            ]),
        searchColumns: ["InvoiceNumber", "CustomerName", "CustomerPhone"]);

    /// <inheritdoc />
    public Task<DataTableResult<AdminInvoiceListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<AdminInvoiceListItemDto>(dataSource, filter, conditions, ct);

    #region Details

    /// <summary>The gateway of the payment behind the invoice, read as one cell.</summary>
    private static readonly string PaymentMethodColumn = $"""
        (SELECT pm."PaymentMethod" FROM {commerce}."Payments" pm
         WHERE pm."Id" = {DapperFluentQueryBuilder<InvoiceEntity>.RootColumn(nameof(InvoiceEntity.PaymentId))})
        """;

    /// <summary>The reference the gateway returned for that payment, read as one cell.</summary>
    private static readonly string TrackingNumberColumn = $"""
        (SELECT pm."TrackingNumber" FROM {commerce}."Payments" pm
         WHERE pm."Id" = {DapperFluentQueryBuilder<InvoiceEntity>.RootColumn(nameof(InvoiceEntity.PaymentId))})
        """;

    /// <inheritdoc />
    public async Task<AdminInvoiceDetailsDto?> GetDetailsAsync(InvoiceId id, CancellationToken ct = default)
    {
        var header = await DapperFluentQueryBuilder<InvoiceEntity>.Create($"{commerce}.Invoices", x => x.Id)
            .Where(x => x.Id, id.Value)
            .WhereFrom<InvoiceEntity>(x => x.IsDeleted, false)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.InvoiceNumber)
            .Select(x => x.InvoiceDate)
            .Select(x => x.OrderId)
            .Select(x => x.CustomerName)
            .Select(x => x.CustomerPhone)
            .Select(x => x.CustomerEmail)
            .Select(x => x.Subtotal)
            .Select(x => x.Discount)
            .Select(x => x.CouponCode)
            .Select(x => x.CouponDiscount)
            .Select(x => x.Tax)
            .Select(x => x.FinalAmount)
            .Select(x => x.PaymentStatus)
            .SelectExpression(PaymentMethodColumn, nameof(AdminInvoiceDetailsDto.PaymentMethod))
            .SelectExpression(TrackingNumberColumn, nameof(AdminInvoiceDetailsDto.TrackingNumber))
            .Limit(1)
            .GetFirstOrDefaultAsync<InvoiceDetailsRow>(dataSource, ct);

        if (header is null)
            return null;

        // Only the columns the line record declares are read, in its order: the table also carries its
        // own id and audit columns, and Dapper matches a positional record by constructor signature.
        var items = await DapperFluentQueryBuilder<InvoiceItemEntity>.Create($"{commerce}.InvoiceItems", x => x.InvoiceId)
            .Where(x => x.InvoiceId, id.Value)
            .ClearSelect()
            .Select(x => x.ProductName)
            .Select(x => x.Quantity)
            .Select(x => x.UnitPrice)
            .Select(x => x.Discount)
            .Select(x => x.TotalPrice)
            .OrderBy(x => x.CreatedAt)
            .GetAllAsync<AdminInvoiceLineDto>(dataSource, ct);

        return new AdminInvoiceDetailsDto(
            header.Id,
            header.InvoiceNumber,
            header.InvoiceDate,
            header.OrderId,
            header.PaymentMethod,
            header.TrackingNumber,
            header.CustomerName,
            header.CustomerPhone,
            header.CustomerEmail,
            header.Subtotal,
            header.Discount,
            header.CouponCode,
            header.CouponDiscount,
            header.Tax,
            header.FinalAmount,
            header.PaymentStatus,
            items);
    }

    /// <summary>One invoice header row, matching the aliases the statement selects.</summary>
    private sealed record InvoiceDetailsRow(
        Guid Id,
        string InvoiceNumber,
        DateTime InvoiceDate,
        Guid OrderId,
        string? CustomerName,
        string? CustomerPhone,
        string? CustomerEmail,
        decimal Subtotal,
        decimal Discount,
        string? CouponCode,
        decimal CouponDiscount,
        decimal Tax,
        decimal FinalAmount,
        int PaymentStatus,
        int? PaymentMethod,
        string? TrackingNumber);

    #endregion
}

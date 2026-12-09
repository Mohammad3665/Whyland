using Whyland.Application.Common.Helpers;

namespace Whyland.Application.Features.Admin.Commerce.Payments.Queries.GetFilterFields;

/// <summary>Handles <see cref="GetPaymentFilterFieldsQuery"/> by reading the payment's own properties through the shared <see cref="FilterFieldCatalog"/> and adding the buyer and order columns the row joins to.</summary>
public sealed class GetPaymentFilterFieldsQueryHandler :
    IQueryHandler<GetPaymentFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    /// <summary>Persian labels for the payment fields.</summary>
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = "شناسه پرداخت",
        ["OrderId"] = "شماره سفارش",
        ["PaymentMethod"] = "روش پرداخت",
        ["Amount"] = "مبلغ",
        ["Status"] = "وضعیت پرداخت",
        ["TrackingNumber"] = "شماره پیگیری",
        ["PaidAt"] = "تاریخ پرداخت",
        ["CreatedAt"] = "تاریخ ایجاد",
        ["CustomerName"] = "نام مشتری",
        ["OrderStatus"] = "وضعیت سفارش",
        ["OrderTotalAmount"] = "مبلغ سفارش",
        ["OrderCreatedAt"] = "تاریخ ثبت سفارش",
    };

    /// <summary>Properties that must never be offered: the gateway handle resolves a callback, so it is not a column an operator browses rows by.</summary>
    private static readonly string[] Hidden =
    [
        "Id",
        "Authority",
        "IsPending",
        "CreatedBy",
        "UpdatedBy",
        "UpdatedAt",
    ];

    /// <summary>Returns the filterable fields of a payment attempt.</summary>
    /// <param name="query">The query to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetPaymentFilterFieldsQuery query,
        CancellationToken ct)
    {
        var fields = FilterFieldCatalog
            .Describe(typeof(Payment), Labels, Hidden)
            .ToList();

        fields.Insert(0, new FilterFieldDto("CustomerName", Labels["CustomerName"], "string", FilterFieldCatalog.Text));
        fields.AddRange(
        [
            new FilterFieldDto("OrderTotalAmount", Labels["OrderTotalAmount"], "number", FilterFieldCatalog.Range),
            new FilterFieldDto("OrderCreatedAt", Labels["OrderCreatedAt"], "date", FilterFieldCatalog.Range),
            new FilterFieldDto(
                "OrderStatus", Labels["OrderStatus"], "enum", FilterFieldCatalog.List,
                [.. Enum.GetNames<OrderStatus>()]),
        ]);

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(fields));
    }
}

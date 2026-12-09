using Whyland.Application.Common.Helpers;

namespace Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetFilterFields;

/// <summary>Handles <see cref="GetOrderFilterFieldsQuery"/> by reading the order's own properties through the shared <see cref="FilterFieldCatalog"/> and adding the buyer, coupon and payment columns the list joins to the row.</summary>
public sealed class GetOrderFilterFieldsQueryHandler :
    IQueryHandler<GetOrderFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    /// <summary>Persian labels for the order fields.</summary>
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = "شماره سفارش",
        ["UserId"] = "شناسه کاربر",
        ["TotalAmount"] = "مبلغ کل",
        ["Status"] = "وضعیت سفارش",
        ["PaidAt"] = "تاریخ پرداخت",
        ["ExpiresAt"] = "مهلت پرداخت",
        ["CouponId"] = "شناسه کوپن",
        ["CouponDiscountAmount"] = "مبلغ تخفیف",
        ["CreatedAt"] = "تاریخ ایجاد",
        ["UpdatedAt"] = "تاریخ آخرین ویرایش",
        ["CustomerName"] = "نام مشتری",
        ["CouponCode"] = "کد تخفیف",
        ["PaymentMethod"] = "روش پرداخت",
        ["PaymentStatus"] = "وضعیت پرداخت",
        ["TrackingNumber"] = "شماره پیگیری",
    };

    /// <summary>Computed and bookkeeping properties that must never be offered: they are not columns of the list, and a deleted order never appears in it.</summary>
    private static readonly string[] Hidden =
    [
        "UserId",
        "CouponId",
        "IsPending",
        "CreatedBy",
        "UpdatedBy",
        "IsDeleted",
        "DeletedAt",
        "DeletedBy",
    ];

    /// <summary>Returns the filterable fields of an order. The three payment entries describe the order's latest attempt, which the list reads as its own columns.</summary>
    /// <param name="query">The query to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetOrderFilterFieldsQuery query,
        CancellationToken ct)
    {
        var fields = FilterFieldCatalog
            .Describe(typeof(Order), Labels, Hidden)
            .ToList();

        var insertIndex = Math.Min(1, fields.Count);
        fields.InsertRange(
            insertIndex,
            [
                new FilterFieldDto("CustomerName", Labels["CustomerName"], "string", FilterFieldCatalog.Text),
                new FilterFieldDto("CouponCode", Labels["CouponCode"], "string", FilterFieldCatalog.Text),
                new FilterFieldDto("TrackingNumber", Labels["TrackingNumber"], "string", FilterFieldCatalog.Text),
            ]);

        fields.AddRange(
        [
            new FilterFieldDto(
                "PaymentMethod", Labels["PaymentMethod"], "enum", FilterFieldCatalog.List,
                [.. Enum.GetNames<PaymentMethod>()]),
            new FilterFieldDto(
                "PaymentStatus", Labels["PaymentStatus"], "enum", FilterFieldCatalog.List,
                [.. Enum.GetNames<PaymentStatus>()]),
        ]);

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(fields));
    }
}

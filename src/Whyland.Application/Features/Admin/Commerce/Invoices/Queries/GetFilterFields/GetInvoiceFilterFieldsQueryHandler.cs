using Whyland.Application.Common.Helpers;

namespace Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetFilterFields;

/// <summary>Handles <see cref="GetInvoiceFilterFieldsQuery"/> by reading the invoice's own properties through the shared <see cref="FilterFieldCatalog"/> and adding the line count the list shows.</summary>
public sealed class GetInvoiceFilterFieldsQueryHandler :
    IQueryHandler<GetInvoiceFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    /// <summary>Persian labels for the invoice fields.</summary>
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = "شناسه فاکتور",
        ["InvoiceNumber"] = "شماره فاکتور",
        ["InvoiceDate"] = "تاریخ صدور",
        ["OrderId"] = "شماره سفارش",
        ["PaymentId"] = "شناسه پرداخت",
        ["UserId"] = "شناسه مشتری",
        ["CustomerName"] = "نام مشتری",
        ["CustomerPhone"] = "شماره تماس مشتری",
        ["CustomerEmail"] = "ایمیل مشتری",
        ["Subtotal"] = "جمع کل",
        ["Discount"] = "تخفیف",
        ["CouponCode"] = "کد تخفیف",
        ["CouponDiscount"] = "تخفیف کد",
        ["Tax"] = "مالیات",
        ["FinalAmount"] = "مبلغ نهایی",
        ["PaymentStatus"] = "وضعیت پرداخت",
        ["ItemCount"] = "تعداد دوره‌ها",
        ["CreatedAt"] = "تاریخ ایجاد",
        ["UpdatedAt"] = "تاریخ ویرایش",
    };

    /// <summary>Properties that must never be offered: soft-delete bookkeeping is not a column an operator browses invoices by.</summary>
    private static readonly string[] Hidden =
    [
        "Id",
        "PaymentId",
        "UserId",
        "CreatedBy",
        "UpdatedBy",
        "IsDeleted",
        "DeletedAt",
        "DeletedBy",
    ];

    /// <summary>Returns the filterable fields of an invoice.</summary>
    /// <param name="query">The query to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the iread only list, or the reason the operation failed.</returns>
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetInvoiceFilterFieldsQuery query,
        CancellationToken ct)
    {
        var fields = FilterFieldCatalog
            .Describe(typeof(Invoice), Labels, Hidden)
            .ToList();

        fields.Add(new FilterFieldDto(
            "ItemCount", Labels["ItemCount"], "number", FilterFieldCatalog.Range));

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(fields));
    }
}

using Whyland.Application.Common.Helpers;

using CouponEntity = Whyland.Domain.Model.Commerce.Coupon.Entities.Coupon;

namespace Whyland.Application.Features.Admin.Commerce.Coupons.Queries.GetFilterFields;

/// <summary>
/// Handles <see cref="GetCouponFilterFieldsQuery"/> by describing the coupon's own properties through
/// the shared <see cref="FilterFieldCatalog"/>.
/// </summary>
public sealed class GetCouponFilterFieldsQueryHandler :
    IQueryHandler<GetCouponFilterFieldsQuery, IReadOnlyList<FilterFieldDto>>
{
    /// <summary>Persian labels for the coupon fields.</summary>
    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Code"] = "کد",
        ["Type"] = "نوع",
        ["Value"] = "مقدار",
        ["MinOrderAmount"] = "حداقل مبلغ سفارش",
        ["UsageLimit"] = "سقف استفاده",
        ["UsedCount"] = "استفاده شده",
        ["StartDate"] = "تاریخ شروع",
        ["EndDate"] = "تاریخ پایان",
        ["IsActive"] = "فعال",
    };

    /// <summary>
    /// Properties that must never be offered: the identifier and the soft-delete/audit columns are
    /// bookkeeping, and a deleted coupon never appears in the list. <c>HasUsageLeft</c> is derived in
    /// memory, so it has no column to filter on — the usage fields next to it do.
    /// </summary>
    private static readonly string[] Hidden =
    [
        "Id",
        "HasUsageLeft",
        "IsDeleted",
        "DeletedAt",
        "DeletedBy",
        "CreatedAt",
        "CreatedBy",
        "UpdatedAt",
        "UpdatedBy",
    ];

    /// <summary>
    /// Returns the filterable fields of a coupon: the entity's own properties, the type dressed with
    /// the page's Persian wording and the status the query repository derives in SQL.
    /// </summary>
    /// <param name="query">The query being handled.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public Task<Result<IReadOnlyList<FilterFieldDto>>> Handle(
        GetCouponFilterFieldsQuery query,
        CancellationToken ct)
    {
        var fields = FilterFieldCatalog
            .Describe(typeof(CouponEntity), Labels, Hidden)
            .ToList();

        // The type is stored as a number but the picker offers the names; the page dresses that box
        // and its chip with the same Persian wording the table shows.
        var typeIndex = fields.FindIndex(x =>
            string.Equals(x.Property, nameof(CouponEntity.Type), StringComparison.OrdinalIgnoreCase));

        if (typeIndex >= 0)
            fields[typeIndex] = new FilterFieldDto("Type", "نوع", "couponType", FilterFieldCatalog.List);

        // The status is not a property of the row: the repository derives it from the database clock
        // the checkout reads, so the generic picker is where it is offered.
        fields.Add(new FilterFieldDto("Status", "وضعیت", "couponStatus", FilterFieldCatalog.List));

        return Task.FromResult(Result<IReadOnlyList<FilterFieldDto>>.Success(fields));
    }
}

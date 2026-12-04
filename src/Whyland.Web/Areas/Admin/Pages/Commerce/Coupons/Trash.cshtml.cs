using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Commerce.Coupons.Trash;
using Whyland.Domain.Model.Commerce.Coupon.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Commerce.Coupons;

/// <summary>«سطل اشغال کدهای تخفیف»: the soft-deleted discount coupons.</summary>
[HasPermission(Permissions.Coupons.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page; the table is filled by <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns one page of rows for the server-side table.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedCouponsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the fields the filter picker can use.</summary>
    /// <returns>The JSON payload, or a failure status.</returns>
    public IActionResult OnGetFields()
        => new JsonResult(new
        {
            isSuccess = true,
            data = new[]
            {
                new FilterFieldDto("code", "کد", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("type", "نوع", "couponType", FilterFieldCatalog.Equality),
                new FilterFieldDto("value", "مقدار", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("minOrderAmount", "حداقل مبلغ سفارش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("usedCount", "تعداد استفاده", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("orderCount", "تعداد سفارش‌ها", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("isActive", "وضعیت پیشین", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("startDate", "تاریخ شروع", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("endDate", "تاریخ پایان", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    /// <summary>Restores the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] CouponId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Coupons.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreCouponCommand(id), ct));

    /// <summary>Permanently deletes the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] CouponId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Coupons.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeCouponCommand(id), ct));

    #endregion
}

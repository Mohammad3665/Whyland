using Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Create;
using Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Delete;
using Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Toggle;
using Whyland.Application.Features.Admin.Commerce.Coupons.Commands.Update;
using Whyland.Application.Features.Admin.Commerce.Coupons.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Commerce.Coupons.Queries.GetForDataTable;
using Whyland.Domain.Model.Commerce.Coupon.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Commerce.Coupons;

/// <summary>
/// «کدهای تخفیف» admin page (sections 9.1–9.3 of the UI/UX doc): wired to the coupon feature
/// commands/queries through <see cref="IDispatcher"/>.
/// Rows are loaded through ?handler=Rows, every mutation runs through the corresponding command
/// handler, and the derived status (Active / Scheduled / Expired / Exhausted / Inactive) is computed
/// by the database, so the badge agrees with the checkout.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks the write key of each handler, which a page attribute cannot express.</param>
[HasPermission(Permissions.Coupons.View)]
public class CouponsModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled through <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>
    /// Returns one page of coupons for the server-side DataTable. The table sends its paging and
    /// ordering parameters, and the generic picker sends its conditions; the query repository
    /// resolves them against its whitelist, including the status column it derives in SQL.
    /// </summary>
    /// <param name="filter">Paging, ordering and search parameters sent by the table.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter, List<FilterCondition>? filters, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCouponsForDataTableQuery(filter, filters), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the fields the generic filter picker can build conditions for.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCouponFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    #region Mutations

    // Each write demands its own key on top of the view key the class carries: opening the list must
    // not be enough to change it.
    /// <summary>Creates a coupon from the create modal (?handler=Create).</summary>
    /// <param name="command">The values submitted in the modal form.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnPostCreateAsync(CreateCouponCommand command, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Coupons.Create)
            ?? ToJson(await dispatcher.Send(command, ct));

    /// <summary>Updates an existing coupon from the edit modal (?handler=Update).</summary>
    /// <param name="command">The values submitted in the modal form, including the coupon id.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnPostUpdateAsync(UpdateCouponCommand command, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Coupons.Edit)
            ?? ToJson(await dispatcher.Send(command, ct));

    /// <summary>Enables or disables a coupon from the list's toggle button (?handler=Toggle).</summary>
    /// <param name="id">The coupon to change.</param>
    /// <param name="isActive">The state the operator asked for.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnPostToggleAsync(
        [FromForm] CouponId id, [FromForm] bool isActive, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Coupons.Edit)
            ?? ToJson(await dispatcher.Send(new ToggleCouponCommand(id, isActive), ct));

    /// <summary>Soft-deletes a coupon from the delete modal (?handler=Delete).</summary>
    /// <param name="id">The coupon to remove from the panel.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnPostDeleteAsync([FromForm] CouponId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Coupons.Delete)
            ?? ToJson(await dispatcher.Send(new DeleteCouponCommand(id), ct));

    #endregion
}

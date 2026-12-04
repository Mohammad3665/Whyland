using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Authorization.Roles.Trash;
using Whyland.Domain.Model.Authorization.Role.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Authorization.Roles;

/// <summary>«سطل اشغال نقش‌ها»: the soft-deleted roles.</summary>
[HasPermission(Permissions.Roles.View)]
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
        var result = await dispatcher.Send(new GetDeletedRolesQuery(), ct);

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
                new FilterFieldDto("title", "عنوان", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("name", "نام (Name)", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("isSystem", "سیستمی", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("userCount", "تعداد کاربران", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("permissionCount", "دسترسی‌ها", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    /// <summary>Restores the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the table script acts on.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] RoleId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Roles.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreRoleCommand(id), ct));

    /// <summary>Permanently deletes the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the table script acts on.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] RoleId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Roles.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeRoleCommand(id), ct));

    #endregion
}

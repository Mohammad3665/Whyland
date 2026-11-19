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
    public void OnGet()
    {
    }

    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedRolesQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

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

    public async Task<IActionResult> OnPostRestoreAsync([FromForm] RoleId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Roles.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreRoleCommand(id), ct));

    public async Task<IActionResult> OnPostPurgeAsync([FromForm] RoleId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Roles.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeRoleCommand(id), ct));

    #endregion
}

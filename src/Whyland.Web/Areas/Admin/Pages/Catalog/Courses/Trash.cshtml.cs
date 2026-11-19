using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Courses.Trash;
using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Catalog.Courses;

/// <summary>
/// «سطل اشغال دوره‌ها»: the course table restricted to soft-deleted rows, with restore and a
/// permanent delete. Deleting a course moved its whole curriculum to the trash as well, so each of
/// those rows can be handled from its own trash page.
/// </summary>
[HasPermission(Permissions.Courses.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    public void OnGet()
    {
    }

    /// <summary>Returns every soft-deleted course for the client-side table.</summary>
    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedCoursesQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Describes the columns the trash picker filters on.</summary>
    public IActionResult OnGetFields()
        => new JsonResult(new
        {
            isSuccess = true,
            data = new[]
            {
                new FilterFieldDto("name", "نام دوره", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("latinName", "نام لاتین", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("slug", "اسلاگ", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("categoryNames", "دسته‌بندی", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("instructorNames", "مدرس", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("price", "قیمت", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("isSaleActive", "فروش فعال", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    public async Task<IActionResult> OnPostRestoreAsync([FromForm] CourseId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreCourseCommand(id), ct));

    public async Task<IActionResult> OnPostPurgeAsync([FromForm] CourseId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeCourseCommand(id), ct));

    #endregion
}

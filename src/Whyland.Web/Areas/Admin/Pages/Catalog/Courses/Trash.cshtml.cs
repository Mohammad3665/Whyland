using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Courses.Trash;
using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Catalog.Courses;

/// <summary>«سطل اشغال دوره‌ها»: the course table restricted to soft-deleted rows, with restore and a permanent delete.</summary>
[HasPermission(Permissions.Courses.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page; the table is filled by <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns every soft-deleted course for the client-side table.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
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
    /// <returns>The JSON payload, or a failure status.</returns>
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
                new FilterFieldDto("isSaleActive", "وضعیت فروش", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    /// <summary>Restores the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] CourseId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreCourseCommand(id), ct));

    /// <summary>Permanently deletes the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] CourseId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeCourseCommand(id), ct));

    #endregion
}

using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.CourseFaqs.Trash;
using Whyland.Application.Features.Admin.Courses.Queries.GetById;
using Whyland.Domain.Model.Catalog.CourseFaq.Identifiers;
using Whyland.Shared.Filters;

using CourseIdentifier = Whyland.Domain.Model.Catalog.Course.Identifiers.CourseId;

namespace Whyland.Web.Areas.Admin.Pages.Catalog.Courses.CourseFaqs;

/// <summary>«سطل اشغال سوالات متداول دوره»: the questions of one course that were soft-deleted.</summary>
[HasPermission(Permissions.Courses.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    [BindProperty(SupportsGet = true)]
    public long CourseId { get; set; }

    public string CourseTitle { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (CourseId <= 0)
            return NotFound();

        var course = await dispatcher.Send(new GetCourseByIdQuery(CourseIdentifier.From(CourseId)), ct);
        if (!course.IsSuccess)
            return NotFound();

        CourseTitle = course.Data!.Name;
        return Page();
    }

    public async Task<IActionResult> OnGetRowsAsync([FromQuery] long courseId, CancellationToken ct)
    {
        var result = await dispatcher.Send(
            new GetDeletedCourseFaqsQuery(CourseIdentifier.From(courseId)), ct);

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
                new FilterFieldDto("title", "عنوان سوال", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("description", "متن پاسخ", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("displayOrder", "ترتیب نمایش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("isActive", "فعال", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    public async Task<IActionResult> OnPostRestoreAsync([FromForm] CourseFaqId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Edit)
            ?? ToJson(await dispatcher.Send(new RestoreCourseFaqCommand(id), ct));

    public async Task<IActionResult> OnPostPurgeAsync([FromForm] CourseFaqId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Edit)
            ?? ToJson(await dispatcher.Send(new PurgeCourseFaqCommand(id), ct));

    #endregion
}

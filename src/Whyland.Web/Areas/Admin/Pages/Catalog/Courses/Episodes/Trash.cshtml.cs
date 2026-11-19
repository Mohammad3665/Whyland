using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Courses.Queries.GetById;
using Whyland.Application.Features.Admin.Episodes.Queries.GetSectionInfo;
using Whyland.Application.Features.Admin.Episodes.Trash;
using Whyland.Domain.Model.Catalog.CourseSection.Identifiers;
using Whyland.Domain.Model.Catalog.Episode.Identifiers;
using Whyland.Shared.Filters;

using CourseIdentifier = Whyland.Domain.Model.Catalog.Course.Identifiers.CourseId;

namespace Whyland.Web.Areas.Admin.Pages.Catalog.Courses.Episodes;

/// <summary>«سطل اشغال اپیزودها»: the episodes of one section that were soft-deleted.</summary>
[HasPermission(Permissions.Courses.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    [BindProperty(SupportsGet = true)]
    public long CourseId { get; set; }

    [BindProperty(SupportsGet = true)]
    public long SectionId { get; set; }

    public string CourseTitle { get; private set; } = string.Empty;

    public string SectionTitle { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (CourseId <= 0 || SectionId <= 0)
            return NotFound();

        var section = await dispatcher.Send(new GetEpisodeSectionInfoQuery(CourseSectionId.From(SectionId)), ct);
        if (!section.IsSuccess || section.Data!.CourseId != CourseId)
            return NotFound();

        var course = await dispatcher.Send(new GetCourseByIdQuery(CourseIdentifier.From(CourseId)), ct);
        if (!course.IsSuccess)
            return NotFound();

        CourseTitle = course.Data!.Name;
        SectionTitle = section.Data.Title;
        return Page();
    }

    public async Task<IActionResult> OnGetRowsAsync([FromQuery] long sectionId, CancellationToken ct)
    {
        var result = await dispatcher.Send(
            new GetDeletedEpisodesQuery(CourseSectionId.From(sectionId)), ct);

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
                new FilterFieldDto("displayOrder", "ترتیب نمایش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("durationSeconds", "مدت زمان (ثانیه)", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("isFree", "رایگان", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("hasVideo", "دارای ویدیو", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("attachmentCount", "تعداد پیوست", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    public async Task<IActionResult> OnPostRestoreAsync([FromForm] long id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Edit)
            ?? ToJson(await dispatcher.Send(new RestoreEpisodeCommand(EpisodeId.From(id)), ct));

    public async Task<IActionResult> OnPostPurgeAsync([FromForm] long id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Edit)
            ?? ToJson(await dispatcher.Send(new PurgeEpisodeCommand(EpisodeId.From(id)), ct));

    #endregion
}

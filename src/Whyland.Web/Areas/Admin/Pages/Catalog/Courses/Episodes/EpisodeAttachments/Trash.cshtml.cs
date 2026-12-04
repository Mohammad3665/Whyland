using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.CourseSections.Queries.GetForCourse;
using Whyland.Application.Features.Admin.Courses.Queries.GetById;
using Whyland.Application.Features.Admin.EpisodeAttachments.Trash;
using Whyland.Application.Features.Admin.Episodes.Queries.GetHeader;
using Whyland.Domain.Model.Catalog.Episode.Identifiers;
using Whyland.Domain.Model.Catalog.EpisodeAttachment.Identifiers;
using Whyland.Shared.Filters;

using CourseIdentifier = Whyland.Domain.Model.Catalog.Course.Identifiers.CourseId;
using EpisodeIdentifier = Whyland.Domain.Model.Catalog.Episode.Identifiers.EpisodeId;

namespace Whyland.Web.Areas.Admin.Pages.Catalog.Courses.Episodes.EpisodeAttachments;

/// <summary>«سطل اشغال پیوست‌ها»: the attachments of one episode that were soft-deleted.</summary>
[HasPermission(Permissions.Courses.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>The course identifier, bound from the route.</summary>
    [BindProperty(SupportsGet = true)]
    public long CourseId { get; set; }

    /// <summary>The section identifier, bound from the route.</summary>
    [BindProperty(SupportsGet = true)]
    public long SectionId { get; set; }

    /// <summary>The episode identifier, bound from the route.</summary>
    [BindProperty(SupportsGet = true)]
    public long EpisodeId { get; set; }

    /// <summary>The course title shown in the breadcrumb.</summary>
    public string CourseTitle { get; private set; } = string.Empty;

    /// <summary>The section title shown in the breadcrumb.</summary>
    public string SectionTitle { get; private set; } = string.Empty;

    /// <summary>The episode title shown in the breadcrumb.</summary>
    public string EpisodeTitle { get; private set; } = string.Empty;

    /// <summary>Loads the page and the titles shown in the breadcrumb.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The rendered page.</returns>
    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (CourseId <= 0 || SectionId <= 0 || EpisodeId <= 0)
            return NotFound();

        var episode = await dispatcher.Send(new GetEpisodeHeaderQuery(EpisodeIdentifier.From(EpisodeId)), ct);
        if (!episode.IsSuccess
            || episode.Data!.SectionId != SectionId
            || episode.Data.CourseId != CourseId)
        {
            return NotFound();
        }

        var sections = await dispatcher.Send(new GetCourseSectionsQuery(CourseIdentifier.From(CourseId)), ct);
        var section = sections.IsSuccess
            ? sections.Data!.FirstOrDefault(s => s.Id == SectionId)
            : null;

        var course = await dispatcher.Send(new GetCourseByIdQuery(CourseIdentifier.From(CourseId)), ct);
        if (section is null || !course.IsSuccess)
            return NotFound();

        CourseTitle = course.Data!.Name;
        SectionTitle = section.Title;
        EpisodeTitle = episode.Data.Title;
        return Page();
    }

    /// <summary>Returns one page of rows for the server-side table.</summary>
    /// <param name="episodeId">The episode whose rows are listed.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetRowsAsync([FromQuery] long episodeId, CancellationToken ct)
    {
        var result = await dispatcher.Send(
            new GetDeletedEpisodeAttachmentsQuery(EpisodeIdentifier.From(episodeId)), ct);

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
                new FilterFieldDto("fileName", "نام فایل", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("contentType", "نوع فایل", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("size", "حجم (بایت)", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    /// <summary>Restores the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] long id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Edit)
            ?? ToJson(await dispatcher.Send(
                new RestoreEpisodeAttachmentCommand(EpisodeAttachmentId.From(id)), ct));

    /// <summary>Permanently deletes the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] long id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Courses.Edit)
            ?? ToJson(await dispatcher.Send(
                new PurgeEpisodeAttachmentCommand(EpisodeAttachmentId.From(id)), ct));

    #endregion
}

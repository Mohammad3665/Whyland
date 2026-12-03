using Whyland.Application.Features.Admin.Courses.Queries.GetById;
using CourseIdentifier = Whyland.Domain.Model.Catalog.Course.Identifiers.CourseId;

namespace Whyland.Web.Areas.Admin.Pages.Catalog.Courses.Comments;

/// <summary>
/// «دیدگاه‌های دوره» admin page: moderates comments belonging to one course.
/// Rows load server-side via ?handler=Rows, filterable fields via ?handler=Fields,
/// details via ?handler=Details and soft-deletion via ?handler=Delete.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks permission keys on write handlers.</param>
[HasPermission(Permissions.Comments.View)]
public class IndexModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService)
    : ScopedCommentListPageModel(dispatcher, authorizationService)
{
    /// <summary>Identifier of the course whose comments are being moderated.</summary>
    [BindProperty(SupportsGet = true)]
    public long CourseId { get; set; }

    /// <summary>Course title displayed in the page header and breadcrumbs.</summary>
    public string CourseTitle { get; private set; } = string.Empty;

    /// <summary>Course slug used for linking to the public course comment thread.</summary>
    public string CourseSlug { get; private set; } = string.Empty;

    /// <inheritdoc />
    protected override long? ScopedCourseId => CourseId;

    /// <summary>Resolves the course title and slug; returns 404 when the course does not exist.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (CourseId <= 0)
            return NotFound();

        var course = await Dispatcher.Send(new GetCourseByIdQuery(CourseIdentifier.From(CourseId)), ct);
        if (!course.IsSuccess || course.Data is null)
            return NotFound();

        CourseTitle = course.Data.Name;
        CourseSlug = course.Data.Slug;
        return Page();
    }
}

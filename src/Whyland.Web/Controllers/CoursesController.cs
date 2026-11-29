using Whyland.Application.Features.Profile.Commands.AddFavorite;
using Whyland.Application.Features.Profile.Commands.RecordEpisodeProgress;
using Whyland.Application.Features.Profile.Commands.RemoveFavorite;
using Whyland.Application.Features.Public.Catalog;
using Whyland.Application.Features.Public.Catalog.Queries.GetCourseCatalog;
using Whyland.Application.Features.Public.Catalog.Queries.GetCoursePage;
using Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateCourseComment;
using Whyland.Application.Features.Public.Interactions.Comments.Commands.DeleteOwnComment;
using Whyland.Application.Features.Public.Interactions.Comments.Queries.GetCourseComments;
using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Shared.Enums;
using Whyland.Shared.Filters;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>
/// The public catalog (s7.2, s13.2): the course listing with its category sidebar, its generic filter
/// picker and its pager, and one published course page with its curriculum and its player.
/// </summary>
/// <remarks>
/// Every control is wired to the server. The sidebar, the price filter, the sort box, the search box,
/// the picker and the pager all produce a real GET of this listing, so the URL always describes what
/// is on screen. The player source is decided here by the application layer and the media endpoint
/// checks the same rule again, so an edited URL cannot stream an unpaid episode.
/// </remarks>
/// <param name="dispatcher">Sends the catalog queries and the wishlist commands.</param>
/// <param name="currentUser">Supplies the signed-in user id, or null for an anonymous visitor.</param>
/// <param name="authorizationService">Checks the course-management permission that grants staff preview.</param>
[Route("courses")]
public sealed class CoursesController(
    IDispatcher dispatcher,
    ICurrentUserService currentUser,
    IAuthorizationService authorizationService) : Controller
{
    /// <summary>How many generic conditions one listing URL may carry.</summary>
    private const int MaxFilterConditions = 10;

    #region Listing

    /// <summary>
    /// Renders the published course listing filtered by the sidebar, the sort box, the search box and
    /// the generic picker. Adding a condition through the picker is a GET that appends it and redirects
    /// to the clean URL, so refreshing the page never adds it twice.
    /// </summary>
    /// <param name="page">The page to show; out-of-range numbers settle on the last real page.</param>
    /// <param name="search">Free text matched against the name and the short description.</param>
    /// <param name="sort">newest, oldest, cheapest, expensive or popular.</param>
    /// <param name="category">Category selected in the sidebar.</param>
    /// <param name="instructor">Instructor profile selected in the sidebar.</param>
    /// <param name="price">all, free or paid.</param>
    /// <param name="filters">Generic conditions already applied.</param>
    /// <param name="newProperty">Field of a condition being added by the picker.</param>
    /// <param name="newOperator">Operator of the condition being added.</param>
    /// <param name="newValue">Value of the condition being added.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] int page = 1,
        [FromQuery] string? search = null,
        [FromQuery] string? sort = null,
        [FromQuery] long? category = null,
        [FromQuery] Guid? instructor = null,
        [FromQuery] string? price = null,
        [FromQuery] List<FilterCondition>? filters = null,
        [FromQuery] string? newProperty = null,
        [FromQuery] string? newOperator = null,
        [FromQuery] string? newValue = null,
        CancellationToken ct = default)
    {
        var conditions = filters?.Where(x => !string.IsNullOrWhiteSpace(x.Property)).ToList() ?? [];

        // A hand-edited page number must not become a negative offset; zero and below mean the first page.
        page = Math.Max(page, 1);

        // The picker adds one condition and answers with the clean URL. An unknown field, an
        // unparsable operator, a blank value or a full list simply leaves the current view as it is.
        if (!string.IsNullOrWhiteSpace(newProperty)
            && PublicCourseCatalogOptions.FilterableProperties.Contains(newProperty.Trim())
            && !string.IsNullOrWhiteSpace(newValue)
            && conditions.Count < MaxFilterConditions
            && Enum.TryParse<FilterOperator>(newOperator, ignoreCase: true, out var comparison))
        {
            conditions.Add(new FilterCondition
            {
                Property = newProperty.Trim(),
                Operator = comparison,
                Value = newValue.Trim(),
            });

            return Redirect(CourseCatalogUrl.Build(
                page: 1,
                search: search,
                sort: sort,
                categoryId: category,
                instructorProfileId: instructor,
                price: price,
                filters: conditions));
        }

        var result = await dispatcher.Send(
            new GetCourseCatalogQuery(page, search, sort, category, instructor, price, conditions),
            ct);

        if (result.IsFailure)
            return StatusCode(StatusCodes.Status500InternalServerError);

        return View(new CourseCatalogViewModel
        {
            Catalog = result.Data,
            Page = result.Data.Courses.Page,
            Search = search,
            Sort = PublicCourseCatalogOptions.NormalizeSort(sort),
            CategoryId = category,
            InstructorProfileId = instructor,
            Price = PublicCourseCatalogOptions.NormalizePriceMode(price),
            Filters = conditions,
        });
    }

    #endregion

    #region Course page

    /// <summary>
    /// Renders one published course. The application layer decides which episode, if any, the caller
    /// may play; the view only receives that episode id, never a storage key.
    /// </summary>
    /// <param name="slug">The URL segment of the course.</param>
    /// <param name="episode">The episode the visitor asked the player to open, when any.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug, [FromQuery] long? episode, CancellationToken ct)
    {
        var isStaff = User.Identity?.IsAuthenticated == true
            && (await authorizationService.AuthorizeAsync(User, null, Permissions.Courses.View)).Succeeded;

        var result = await dispatcher.Send(
            new GetCoursePageQuery(slug, currentUser.UserId, isStaff, episode),
            ct);

        if (result.IsFailure)
            return NotFound();

        // The buyer's last opened episode is what the purchased-course list resumes from (s4.7.3).
        // Only an owner reaches this branch, and a failure to store it never breaks the page.
        if (result.Data.Viewer.IsEnrolled
            && result.Data.ActiveEpisodeId is { } watchedEpisodeId
            && currentUser.UserId is { } ownerId)
        {
            await dispatcher.Send(
                new RecordEpisodeProgressCommand(ownerId, CourseId.From(result.Data.Course.Id), watchedEpisodeId),
                ct);
        }

        var comments = await dispatcher.Send(
            new GetCourseCommentsQuery(result.Data.Course.Id, currentUser.UserId?.Value), ct);

        return View(new CourseDetailsViewModel
        {
            Page = result.Data,
            Comments = comments.IsSuccess ? comments.Data : [],
        });
    }

    /// <summary>
    /// Stores where the buyer stopped watching an episode so the next visit resumes there (s4.7.3).
    /// </summary>
    /// <remarks>
    /// The player reports while it plays and again when the page is hidden or closed, so a closed tab,
    /// a closed browser or a navigation away keeps the position. The account always comes from the
    /// cookie and the handler re-checks the purchase, so a crafted body cannot record anything else.
    /// </remarks>
    /// <param name="courseId">The course the episode belongs to.</param>
    /// <param name="episodeId">The episode being watched.</param>
    /// <param name="positionSeconds">Playback position the player reports, in whole seconds.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpPost("{courseId:long}/progress")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Progress(
        long courseId,
        [FromForm] long episodeId,
        [FromForm] int positionSeconds,
        CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return Unauthorized();

        // A player can report any number; the stored position stays inside one day of playback.
        positionSeconds = Math.Clamp(positionSeconds, 0, 86_400);

        // Staff preview the same episodes as buyers, so their position is recorded too.
        var isStaff = (await authorizationService.AuthorizeAsync(User, null, Permissions.Courses.View)).Succeeded;

        await dispatcher.Send(
            new RecordEpisodeProgressCommand(
                userId.Value,
                CourseId.From(courseId),
                episodeId,
                positionSeconds,
                isStaff),
            ct);

        // The player ignores the body; an empty acknowledgement keeps the beacon small.
        return NoContent();
    }

    #endregion

    #region Wishlist

    /// <summary>
    /// Adds or removes the course on the signed-in account's wishlist. The account always comes from
    /// the cookie; the form only names the course and the intent.
    /// </summary>
    /// <param name="courseId">The course the heart button belonged to.</param>
    /// <param name="slug">The course page to return to.</param>
    /// <param name="intent">add or remove.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpPost("{courseId:long}/wishlist")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Wishlist(
        long courseId,
        [FromForm] string slug,
        [FromForm] string intent,
        CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return RedirectToAction(nameof(AccountController.Login), "Account");

        var remove = string.Equals(intent, "remove", StringComparison.OrdinalIgnoreCase);

        var result = remove
            ? await dispatcher.Send(new RemoveFavoriteCommand(userId.Value, CourseId.From(courseId)), ct)
            : await dispatcher.Send(new AddFavoriteCommand(userId.Value, CourseId.From(courseId)), ct);

        // Repeating the same intent is not an error the reader should see; it is the state they wanted.
        if (result.IsFailure && !IsAlreadyInThatState(result.Error.Code))
            TempData["CourseError"] = result.Error.Description;
        else
            TempData["CourseMessage"] = remove
                ? "دوره از علاقه‌مندی‌ها حذف شد."
                : "دوره به علاقه‌مندی‌ها اضافه شد.";

        return RedirectToAction(nameof(Details), new { slug });
    }

    #endregion

    #region Comments

    /// <summary>
    /// Writes a comment on the course, or a reply to one of its comments. The author always comes
    /// from the cookie; the form only carries the text and, for a reply, the parent comment.
    /// </summary>
    /// <param name="courseId">The course being commented on.</param>
    /// <param name="slug">The course page to return to.</param>
    /// <param name="body">The comment text.</param>
    /// <param name="parentId">The comment being answered, when this is a reply.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpPost("{courseId:long}/comments")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(
        long courseId,
        [FromForm] string slug,
        [FromForm] string body,
        [FromForm] long? parentId,
        CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return RedirectToAction(nameof(AccountController.Login), "Account");

        var result = await dispatcher.Send(
            new CreateCourseCommentCommand(courseId, userId.Value.Value, body, parentId), ct);

        if (result.IsFailure)
            TempData["CourseError"] = result.Error.Description;
        else
            TempData["CourseMessage"] = parentId is null
                ? "دیدگاه شما ثبت شد."
                : "پاسخ شما ثبت شد.";

        return Redirect($"{Url.Action(nameof(Details), new { slug })}#comments");
    }

    /// <summary>
    /// Removes one of the signed-in account's own comments. The handler re-checks the ownership, so
    /// a crafted id cannot delete someone else's comment.
    /// </summary>
    /// <param name="courseId">The course the comment belongs to.</param>
    /// <param name="commentId">The comment to remove.</param>
    /// <param name="slug">The course page to return to.</param>
    /// <param name="ct">A token to cancel the request.</param>
    [HttpPost("{courseId:long}/comments/{commentId:long}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(
        long courseId,
        long commentId,
        [FromForm] string slug,
        CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return RedirectToAction(nameof(AccountController.Login), "Account");

        var result = await dispatcher.Send(
            new DeleteOwnCommentCommand(commentId, userId.Value.Value), ct);

        if (result.IsFailure)
            TempData["CourseError"] = result.Error.Description;
        else
            TempData["CourseMessage"] = "دیدگاه شما حذف شد.";

        return Redirect($"{Url.Action(nameof(Details), new { slug })}#comments");
    }

    #endregion

    /// <summary>Whether a wishlist failure only says the link was already in the requested state.</summary>
    /// <param name="code">The stable error code of the failed command.</param>
    private static bool IsAlreadyInThatState(string? code) =>
        code is "AlreadyInWishlist" or "NotInWishlist";
}

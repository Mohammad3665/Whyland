using Whyland.Application.Features.Admin.Comments.Commands.Delete;
using Whyland.Application.Features.Admin.Comments.Commands.Purge;
using Whyland.Application.Features.Admin.Comments.Commands.Restore;
using Whyland.Application.Features.Admin.Comments.Queries.GetById;
using Whyland.Application.Features.Admin.Comments.Queries.GetDeletedForDataTable;
using Whyland.Application.Features.Admin.Comments.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Comments.Queries.GetForDataTable;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Shared.Dtos.Interactions.Comment;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages;

/// <summary>Shared base for per-course and per-article admin comment moderation pages, enforcing server-side target scoping across table reads, details lookups and mutations.</summary>
/// <param name="dispatcher">The interface used to dispatch comment commands and queries.</param>
/// <param name="authorizationService">Checks permission keys on write handlers.</param>
public abstract class ScopedCommentsBasePageModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    #region Fields
    /// <summary>The dispatcher exposed to subclasses for target lookups.</summary>
    protected IDispatcher Dispatcher => dispatcher;

    /// <summary>Course scope identifier when moderating course comments; otherwise null.</summary>
    protected virtual long? ScopedCourseId => null;

    /// <summary>Blog post scope identifier when moderating article comments; otherwise null.</summary>
    protected virtual long? ScopedBlogPostId => null;
    #endregion

    /// <summary>Returns the filterable fields available to scoped comment DataTables (?handler=Fields).</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCommentFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Resolves a comment by id only if it belongs to the current page's target scope.</summary>
    /// <param name="id">Comment identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    protected async Task<CommentDto?> FindScopedCommentAsync(long id, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCommentByIdQuery(id), ct);
        if (!result.IsSuccess || result.Data is not { } comment)
            return null;

        if (ScopedCourseId is { } courseId && comment.CourseId != courseId)
            return null;

        if (ScopedBlogPostId is { } blogPostId && comment.BlogPostId != blogPostId)
            return null;

        return comment;
    }

    /// <summary>Uniform 404 JSON response returned when a comment does not belong to the page's target.</summary>
    /// <returns>The 404 JSON envelope.</returns>
    protected static JsonResult ScopedNotFoundJson()
        => new(new { isSuccess = false, message = "دیدگاه مورد نظر در این بخش یافت نشد." })
        {
            StatusCode = StatusCodes.Status404NotFound,
        };
}

/// <summary>Base page model for live scoped comment moderation DataTables (Course and BlogPost comments).</summary>
/// <param name="dispatcher">The interface used to dispatch comment commands and queries.</param>
/// <param name="authorizationService">Checks permission keys on write handlers.</param>
public abstract class ScopedCommentListPageModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService)
    : ScopedCommentsBasePageModel(dispatcher, authorizationService)
{
    /// <summary>Returns one paged slice of live comments belonging to the current target (?handler=Rows).</summary>
    /// <param name="filter">Paging, ordering and search parameters.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter,
        List<FilterCondition>? filters,
        CancellationToken ct)
    {
        var result = await Dispatcher.Send(
            new GetCommentsForDataTableQuery(filter, filters, ScopedCourseId, ScopedBlogPostId),
            ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Reads one comment in full for the details modal (?handler=Details).</summary>
    /// <param name="id">Comment identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetDetailsAsync(long id, CancellationToken ct)
    {
        var comment = await FindScopedCommentAsync(id, ct);
        return comment is null
            ? ScopedNotFoundJson()
            : new JsonResult(new { isSuccess = true, data = comment });
    }

    /// <summary>Soft-deletes a scoped comment and its descendant replies (?handler=Delete).</summary>
    /// <param name="id">Identifier of the comment to remove.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnPostDeleteAsync([FromForm] CommentId id, CancellationToken ct)
    {
        if (await DenyUnlessAsync(Permissions.Comments.Delete) is { } denied)
            return denied;

        if (await FindScopedCommentAsync(id.Value, ct) is null)
            return ScopedNotFoundJson();

        return ToJson(await Dispatcher.Send(new DeleteCommentCommand(id), ct));
    }
}

/// <summary>Base page model for scoped comment trash tables (Course and BlogPost comment trash).</summary>
/// <param name="dispatcher">The interface used to dispatch comment trash commands and queries.</param>
/// <param name="authorizationService">Checks permission keys on write handlers.</param>
public abstract class ScopedCommentTrashPageModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService)
    : ScopedCommentsBasePageModel(dispatcher, authorizationService)
{
    /// <summary>Returns soft-deleted comments belonging to the current target (?handler=Rows).</summary>
    /// <param name="filter">Paging, ordering and search parameters.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter,
        List<FilterCondition>? filters,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(filter.Length))
        {
            filter.Length = "10000";
            filter.Start = "0";
        }

        var result = await Dispatcher.Send(
            new GetDeletedCommentsForDataTableQuery(filter, filters, ScopedCourseId, ScopedBlogPostId),
            ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Restores a soft-deleted comment belonging to the current target (?handler=Restore).</summary>
    /// <param name="id">Identifier of the comment to restore.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] CommentId id, CancellationToken ct)
    {
        if (await DenyUnlessAsync(Permissions.Comments.Delete) is { } denied)
            return denied;

        if (await FindScopedCommentAsync(id.Value, ct) is null)
            return ScopedNotFoundJson();

        return ToJson(await Dispatcher.Send(new RestoreCommentCommand(id), ct));
    }

    /// <summary>Permanently removes a trashed comment belonging to the current target (?handler=Purge).</summary>
    /// <param name="id">Identifier of the comment to purge.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] CommentId id, CancellationToken ct)
    {
        if (await DenyUnlessAsync(Permissions.Comments.Delete) is { } denied)
            return denied;

        if (await FindScopedCommentAsync(id.Value, ct) is null)
            return ScopedNotFoundJson();

        return ToJson(await Dispatcher.Send(new PurgeCommentCommand(id), ct));
    }
}

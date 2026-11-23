using Whyland.Application.Features.Admin.Comments.Commands.Delete;
using Whyland.Application.Features.Admin.Comments.Queries.GetById;
using Whyland.Application.Features.Admin.Comments.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Comments.Queries.GetForDataTable;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Interactions.Comments;

/// <summary>
/// «دیدگاه‌ها» admin page: moderates the comments customers write on courses and blog posts.
/// Rows are loaded through ?handler=Rows, one row is read in full through ?handler=Details for the
/// modal, filterable fields through ?handler=Fields, and removal runs through ?handler=Delete.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks the write key of each handler, which a page attribute cannot express.</param>
[HasPermission(Permissions.Comments.View)]
public class CommentsModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled client-side.</summary>
    public void OnGet()
    {
    }

    /// <summary>
    /// Returns the comment rows: the excerpt, the target with its slug, the author and the creation time.
    /// </summary>
    /// <param name="filter">Paging, sorting and search parameters.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The flat data-table envelope, or a 500 status with an error message.</returns>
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

        var result = await dispatcher.Send(
            new GetCommentsForDataTableQuery(filter, filters), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>
    /// Returns the fields the table can be filtered on, so the picker is built from the model.
    /// </summary>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCommentFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Reads one comment in full for the details modal (?handler=Details).</summary>
    /// <param name="id">The comment identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The comment, or the flat failure envelope.</returns>
    public async Task<IActionResult> OnGetDetailsAsync(long id, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCommentByIdQuery(id), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : new JsonResult(new { isSuccess = false, message = MainMessage(result.Error) })
            {
                StatusCode = StatusCodes.Status400BadRequest,
            };
    }

    /// <summary>Soft-deletes a comment from the delete modal (?handler=Delete).</summary>
    /// <param name="id">The identifier of the comment to remove.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A flat <c>{isSuccess, message}</c> envelope.</returns>
    public async Task<IActionResult> OnPostDeleteAsync([FromForm] CommentId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Comments.Delete)
            ?? ToJson(await dispatcher.Send(new DeleteCommentCommand(id), ct));
}

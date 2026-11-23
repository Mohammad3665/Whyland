using Microsoft.AspNetCore.Mvc;
using Whyland.Application.Features.Admin.Comments.Commands.Purge;
using Whyland.Application.Features.Admin.Comments.Commands.Restore;
using Whyland.Application.Features.Admin.Comments.Queries.GetDeletedForDataTable;
using Whyland.Application.Features.Admin.Comments.Queries.GetFilterFields;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Interactions.Comments;

/// <summary>
/// «سطل اشغال دیدگاه‌ها» admin page: soft-deleted comments with restore and permanent delete actions.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks permission keys on mutations.</param>
[HasPermission(Permissions.Comments.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    public void OnGet()
    {
    }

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
            new GetDeletedCommentsForDataTableQuery(filter, filters), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCommentFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    #region Mutations

    public async Task<IActionResult> OnPostRestoreAsync([FromForm] CommentId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Comments.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreCommentCommand(id), ct));

    public async Task<IActionResult> OnPostPurgeAsync([FromForm] CommentId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Comments.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeCommentCommand(id), ct));

    #endregion
}

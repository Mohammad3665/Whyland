using Whyland.Application.Features.Admin.BlogCategories.Commands.Purge;
using Whyland.Application.Features.Admin.BlogCategories.Commands.Restore;
using Whyland.Application.Features.Admin.BlogCategories.Queries.GetDeletedForDataTable;
using Whyland.Application.Features.Admin.BlogCategories.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Users.Queries.GetOptions;
using Whyland.Domain.Model.Blog.BlogCategory.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Blog.BlogCategories;

/// <summary>«سطل اشغال دسته‌بندی‌های مقالات» page: the same table, filter picker and details modal as the live listing, restricted to the soft-deleted categories. Each row can be restored or permanently deleted.</summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks the write key of each handler.</param>
[HasPermission(Permissions.BlogCategories.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled through <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns the soft-deleted blog categories in one page, with their deletion stamp.</summary>
    /// <param name="filter">Paging, ordering and search parameters.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The flat <c>DataTableResult&lt;BlogCategoryTrashItemDto&gt;</c> envelope.</returns>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter, List<FilterCondition>? filters, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(filter.Length))
        {
            filter.Length = "10000";
            filter.Start = "0";
        }

        var result = await dispatcher.Send(
            new GetDeletedBlogCategoriesForDataTableQuery(filter, filters), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the fields the trash table can be filtered or sorted on.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetBlogCategoryFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the accounts the author filters pick from.</summary>
    /// <param name="field">The filter field being filled, e.g. <c>CreatedBy</c>.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetUserOptionsAsync([FromQuery] string field, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetUserOptionsQuery(field), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    #region Mutations

    /// <summary>Brings a trashed blog category back to the live listing (?handler=Restore).</summary>
    /// <param name="id">The identifier of the category to restore.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A flat <c>{isSuccess, message}</c> envelope.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] BlogCategoryId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.BlogCategories.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreBlogCategoryCommand(id), ct));

    /// <summary>Permanently deletes a trashed blog category (?handler=Purge).</summary>
    /// <param name="id">The identifier of the category to delete for good.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A flat <c>{isSuccess, message}</c> envelope.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] BlogCategoryId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.BlogCategories.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeBlogCategoryCommand(id), ct));

    #endregion
}

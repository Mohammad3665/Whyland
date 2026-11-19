using Whyland.Application.Features.Admin.Categories.Commands.Purge;
using Whyland.Application.Features.Admin.Categories.Commands.Restore;
using Whyland.Application.Features.Admin.Categories.Queries.GetDeletedForDataTable;
using Whyland.Application.Features.Admin.Categories.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Users.Queries.GetOptions;
using Whyland.Domain.Model.Catalog.Category.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Catalog.Categories;

/// <summary>
/// «سطل اشغال دسته‌بندی‌ها» page: the same table, filter picker and details modal as the live
/// listing, restricted to the categories that were soft-deleted. Each row can be restored (which
/// clears the deletion stamp and returns it to the live list) or permanently deleted.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks the write key of each handler.</param>
[HasPermission(Permissions.Categories.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled through <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>
    /// Returns the soft-deleted categories in one page. The rows carry the deletion stamp the live
    /// listing no longer returns, so the details modal can say when and by whom the row was removed.
    /// </summary>
    /// <param name="filter">Paging, ordering and search parameters.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The flat <c>DataTableResult&lt;CategoryTrashItemDto&gt;</c> envelope.</returns>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter, List<FilterCondition>? filters, CancellationToken ct)
    {
        // One big page, exactly like the live listing: the table pages client-side.
        if (string.IsNullOrWhiteSpace(filter.Length))
        {
            filter.Length = "10000";
            filter.Start = "0";
        }

        var result = await dispatcher.Send(
            new GetDeletedCategoriesForDataTableQuery(filter, filters), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the fields the trash table can be filtered or sorted on.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetCategoryFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the accounts the author filters pick from.</summary>
    /// <param name="field">The filter field being filled, e.g. <c>CreatedBy</c>.</param>
    /// <param name="ct">A token to cancel the operation.</param>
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

    /// <summary>Brings a trashed category back to the live listing (?handler=Restore).</summary>
    /// <param name="id">The identifier of the category to restore.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A flat <c>{isSuccess, message}</c> envelope.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] CategoryId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Categories.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreCategoryCommand(id), ct));

    /// <summary>Permanently deletes a trashed category (?handler=Purge).</summary>
    /// <param name="id">The identifier of the category to delete for good.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A flat <c>{isSuccess, message}</c> envelope.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] CategoryId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Categories.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeCategoryCommand(id), ct));

    #endregion
}

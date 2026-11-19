using Whyland.Application.Features.Admin.BlogCategories.Queries.GetForDataTable;
using Whyland.Application.Features.Admin.BlogPosts.Commands.Purge;
using Whyland.Application.Features.Admin.BlogPosts.Commands.Restore;
using Whyland.Application.Features.Admin.BlogPosts.Queries.GetDeletedForDataTable;
using Whyland.Application.Features.Admin.BlogPosts.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Users.Queries.GetOptions;
using Whyland.Domain.Model.Blog.BlogPost.Entities;
using Whyland.Domain.Model.Blog.BlogPost.Identifiers;
using Whyland.Shared.Dtos.Identity.User;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Blog.BlogPosts;

/// <summary>
/// «سطل اشغال مقالات» page: the same table, filter picker and details modal as the live listing,
/// restricted to the soft-deleted posts. Each row can be restored (returning to the live list) or
/// permanently deleted, which also removes its stored cover image.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch commands and queries.</param>
/// <param name="authorizationService">Checks the write key of each handler.</param>
[HasPermission(Permissions.Blogs.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled through <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns the soft-deleted posts in one page, with their deletion stamp.</summary>
    /// <param name="filter">Paging, sorting and free-text search parameters.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The flat <c>DataTableResult&lt;BlogPostTrashItemDto&gt;</c> envelope.</returns>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter, List<FilterCondition>? filters, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(filter.Length))
        {
            filter.Length = "10000";
            filter.Start = "0";
        }

        var result = await dispatcher.Send(
            new GetDeletedBlogPostsForDataTableQuery(filter, filters), ct);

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
        var result = await dispatcher.Send(new GetBlogPostFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>
    /// Returns the two option lists the category/author filter kinds need. The trash picker is the
    /// same widget as the live page's, so it reads the same lists.
    /// </summary>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetFormOptionsAsync(CancellationToken ct)
    {
        var categoryFilter = new DataTableFilter { Length = "10000", Start = "0" };

        var categoriesResult = await dispatcher.Send(
            new GetBlogCategoriesForDataTableQuery(categoryFilter), ct);
        if (categoriesResult.IsFailure)
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(categoriesResult.Error) });

        var authorsResult = await dispatcher.Send(
            new GetUserOptionsQuery(nameof(BlogPost.AuthorId)), ct);
        if (authorsResult.IsFailure)
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(authorsResult.Error) });

        var categories = (categoriesResult.Data?.Data ?? [])
            .Select(x => new { x.Id, x.Name, x.Depth, x.IsActive })
            .ToList();

        return new JsonResult(new
        {
            isSuccess = true,
            data = new { categories, authors = authorsResult.Data ?? new List<UserOptionDto>() },
        });
    }

    #region Mutations

    /// <summary>Brings a trashed post back to the live listing (?handler=Restore).</summary>
    /// <param name="id">The identifier of the post to restore.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A flat <c>{isSuccess, message}</c> envelope.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] BlogPostId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Blogs.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreBlogPostCommand(id), ct));

    /// <summary>Permanently deletes a trashed post and its image (?handler=Purge).</summary>
    /// <param name="id">The identifier of the post to delete for good.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A flat <c>{isSuccess, message}</c> envelope.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] BlogPostId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Blogs.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeBlogPostCommand(id), ct));

    #endregion
}

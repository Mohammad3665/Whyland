using Whyland.Application.Common.Helpers;
using Whyland.Application.Features.Admin.Faqs.Trash;
using Whyland.Domain.Model.Content.Faq.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Content.Faqs;

/// <summary>«سطل اشغال سوالات متداول»: the soft-deleted site FAQs.</summary>
[HasPermission(Permissions.Faqs.View)]
public class TrashModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page; the table is filled by <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns one page of rows for the server-side table.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON payload, or a failure status.</returns>
    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedFaqsQuery(), ct);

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
                new FilterFieldDto("title", "عنوان سوال", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("description", "متن پاسخ", "string", FilterFieldCatalog.Text),
                new FilterFieldDto("displayOrder", "ترتیب نمایش", "number", FilterFieldCatalog.Range),
                new FilterFieldDto("isActive", "فعال", "boolean", FilterFieldCatalog.Equality),
                new FilterFieldDto("createdAt", "تاریخ ایجاد", "date", FilterFieldCatalog.Range),
                new FilterFieldDto("deletedAt", "تاریخ حذف", "date", FilterFieldCatalog.Range),
            },
        });

    #region Mutations

    /// <summary>Restores the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostRestoreAsync([FromForm] FaqId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Faqs.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreFaqCommand(id), ct));

    /// <summary>Permanently deletes the row with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The JSON envelope the trash table acts on.</returns>
    public async Task<IActionResult> OnPostPurgeAsync([FromForm] FaqId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Faqs.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeFaqCommand(id), ct));

    #endregion
}

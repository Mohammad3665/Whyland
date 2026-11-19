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
    public void OnGet()
    {
    }

    public async Task<IActionResult> OnGetRowsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetDeletedFaqsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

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

    public async Task<IActionResult> OnPostRestoreAsync([FromForm] FaqId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Faqs.Delete)
            ?? ToJson(await dispatcher.Send(new RestoreFaqCommand(id), ct));

    public async Task<IActionResult> OnPostPurgeAsync([FromForm] FaqId id, CancellationToken ct)
        => await DenyUnlessAsync(Permissions.Faqs.Delete)
            ?? ToJson(await dispatcher.Send(new PurgeFaqCommand(id), ct));

    #endregion
}

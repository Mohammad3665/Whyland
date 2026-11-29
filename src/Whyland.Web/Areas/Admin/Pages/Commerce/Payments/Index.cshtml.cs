using Whyland.Application.Features.Admin.Commerce.Payments.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Commerce.Payments.Queries.GetForDataTable;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Commerce.Payments;

/// <summary>
/// «پرداخت‌ها» admin page (sections 8.1 / 8.2 of the UI/UX doc): the read-only list of payment attempts,
/// wired to the payment query through <see cref="IDispatcher"/>.
/// Rows are loaded through ?handler=Rows; payments are opened by the payment flow, so the page ships no
/// mutation and the details modal reads the row it was opened from.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch queries.</param>
/// <param name="authorizationService">The base page's permission check.</param>
[HasPermission(Permissions.Payments.View)]
public class PaymentsModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled client-side through <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns the payment attempts in a single page that the client-side DataTable consumes.</summary>
    /// <param name="filter">Paging, ordering and search parameters sent by the table.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter, List<FilterCondition>? filters, CancellationToken ct)
    {
        // Newest attempt first until the table picks a column, which is what the page showed before.
        if (string.IsNullOrWhiteSpace(filter.SortColumn))
        {
            filter.SortColumn = "createdAt";
            filter.SortColumnDirection = "desc";
        }

        var result = await dispatcher.Send(new GetPaymentsForDataTableQuery(filter, filters), ct);

        return result.IsSuccess
            ? new JsonResult(result.Data)
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns the fields the generic filter picker can build conditions for.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetFieldsAsync(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetPaymentFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }
}

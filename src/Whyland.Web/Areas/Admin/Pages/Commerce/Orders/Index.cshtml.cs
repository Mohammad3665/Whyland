using Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetDetails;
using Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Commerce.Orders.Queries.GetForDataTable;
using Whyland.Domain.Model.Commerce.Order.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Commerce.Orders;

/// <summary>
/// «سفارشات» admin page (sections 7.1 / 7.2 of the UI/UX doc): the read-only order list, wired to the
/// order queries through <see cref="IDispatcher"/>.
/// Rows are loaded through ?handler=Rows and the details modal asks ?handler=Details for the order it
/// is about to show; orders are created by the storefront, so the page ships no mutation.
/// </summary>
/// <param name="dispatcher">The interface used to dispatch queries.</param>
/// <param name="authorizationService">The base page's permission check.</param>
[HasPermission(Permissions.Orders.View)]
public class OrdersModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled client-side through <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns the orders in a single page that the client-side DataTable consumes.</summary>
    /// <param name="filter">Paging, ordering and search parameters sent by the table.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter, List<FilterCondition>? filters, CancellationToken ct)
    {
        // Newest order first until the table picks a column, which is what the page showed before.
        if (string.IsNullOrWhiteSpace(filter.SortColumn))
        {
            filter.SortColumn = "createdAt";
            filter.SortColumnDirection = "desc";
        }

        var result = await dispatcher.Send(new GetOrdersForDataTableQuery(filter, filters), ct);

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
        var result = await dispatcher.Send(new GetOrderFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns one order with its customer, its lines and its latest payment (?handler=Details).</summary>
    /// <param name="id">The order the details modal is showing.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetDetailsAsync([FromQuery] OrderId id, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetOrderDetailsQuery(id), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status400BadRequest,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }
}

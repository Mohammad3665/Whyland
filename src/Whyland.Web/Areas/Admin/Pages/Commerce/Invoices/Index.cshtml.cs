using Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetDetails;
using Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetFilterFields;
using Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetForDataTable;
using Whyland.Application.Features.Admin.Commerce.Invoices.Queries.GetPdf;
using Whyland.Domain.Model.Commerce.Invoice.Identifiers;
using Whyland.Shared.Filters;

namespace Whyland.Web.Areas.Admin.Pages.Commerce.Invoices;

/// <summary>
/// «فاکتورها» admin page: the list of issued invoices, wired to the invoice queries through
/// <see cref="IDispatcher"/>.
/// <para>
/// An issued invoice is an immutable snapshot (s10), so the page ships no mutation: rows are loaded
/// through ?handler=Rows, the details modal asks ?handler=Details and the PDF button reads
/// ?handler=Pdf — the same renderer the customer's download uses.
/// </para>
/// </summary>
/// <param name="dispatcher">The interface used to dispatch queries.</param>
/// <param name="authorizationService">The base page's permission check.</param>
[HasPermission(Permissions.Invoices.View)]
public class InvoicesModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    /// <summary>Renders the page scaffold; the table body is filled client-side through <see cref="OnGetRowsAsync"/>.</summary>
    public void OnGet()
    {
    }

    /// <summary>Returns the invoices in a single page that the client-side DataTable consumes.</summary>
    /// <param name="filter">Paging, ordering and search parameters sent by the table.</param>
    /// <param name="filters">Conditions built by the generic filter picker.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetRowsAsync(
        DataTableFilter filter, List<FilterCondition>? filters, CancellationToken ct)
    {
        // Newest invoice first until the table picks a column, which is what the page shows on open.
        if (string.IsNullOrWhiteSpace(filter.SortColumn))
        {
            filter.SortColumn = "invoiceDate";
            filter.SortColumnDirection = "desc";
        }

        var result = await dispatcher.Send(new GetInvoicesForDataTableQuery(filter, filters), ct);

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
        var result = await dispatcher.Send(new GetInvoiceFilterFieldsQuery(), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status500InternalServerError,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Returns one invoice with its frozen snapshots and lines (?handler=Details).</summary>
    /// <param name="id">The invoice the details modal is showing.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetDetailsAsync([FromQuery] InvoiceId id, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetInvoiceDetailsQuery(id), ct);

        return result.IsSuccess
            ? new JsonResult(new { isSuccess = true, data = result.Data })
            : StatusCode(
                StatusCodes.Status400BadRequest,
                new { isSuccess = false, message = MainMessage(result.Error) });
    }

    /// <summary>Downloads one invoice as the same PDF the customer receives (?handler=Pdf).</summary>
    /// <param name="id">The invoice to render.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public async Task<IActionResult> OnGetPdfAsync([FromQuery] InvoiceId id, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetAdminInvoicePdfQuery(id), ct);

        if (result.IsFailure || result.Data is null)
            return NotFound();

        return File(result.Data.Content, "application/pdf", result.Data.FileName);
    }
}

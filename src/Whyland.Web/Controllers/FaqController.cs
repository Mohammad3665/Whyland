using Whyland.Application.Features.Public.Content.Queries.GetPublicFaqs;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>The public FAQ page: the active site FAQs the admin manages, in display order.</summary>
/// <param name="dispatcher">Sends the FAQ query.</param>
[Route("faq")]
public sealed class FaqController(IDispatcher dispatcher) : Controller
{
    /// <summary>Renders the active FAQs.</summary>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The resulting value.</returns>
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetPublicFaqsQuery(), ct);

        if (result.IsFailure)
            return StatusCode(StatusCodes.Status500InternalServerError);

        return View(new FaqPageViewModel { Faqs = result.Data });
    }
}

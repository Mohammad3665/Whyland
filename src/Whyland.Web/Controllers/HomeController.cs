using Whyland.Application.Features.Public.Content.Queries.GetHomePage;
using Whyland.Shared.Dtos.Content.PublicHome;
using Whyland.Web.ViewModels;

namespace Whyland.Web.Controllers;

/// <summary>The public landing page (anonymous) and the pages the error pipeline falls back to.</summary>
public class HomeController : Controller
{
    /// <summary>Renders the public home page.</summary>
    /// <param name="dispatcher">Sends the home page query.</param>
    /// <param name="ct">A token to cancel the request.</param>
    /// <returns>The resulting value.</returns>
    [HttpGet]
    public async Task<IActionResult> Index([FromServices] IDispatcher dispatcher, CancellationToken ct)
    {
        var result = await dispatcher.Send(new GetHomePageQuery(), ct);

        return View(new HomePageViewModel
        {
            Page = result.IsSuccess
                ? result.Data
                : new PublicHomePageDto([], []),
        });
    }

    /// <summary>The 500 page an unhandled exception is re-executed into outside development.</summary>
    /// <returns>The resulting value.</returns>
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewData["TraceId"] = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;

        return View();
    }

    /// <summary>Renders the page for a status code no endpoint answered (400, 403, 404, ...).</summary>
    /// <param name="code">The original status code supplied by the re-execution.</param>
    /// <returns>The resulting value.</returns>
    [HttpGet]
    [ActionName("StatusCode")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult RenderStatusCode(int code = StatusCodes.Status404NotFound)
    {
        // A 401 tells an anonymous caller that the address exists; a 404 says nothing.
        var effectiveCode = code == StatusCodes.Status401Unauthorized
            ? StatusCodes.Status404NotFound
            : code;

        // The re-execution carries the original status, but setting it again keeps the response
        // honest if this action is ever reached directly.
        Response.StatusCode = effectiveCode;
        ViewData["StatusCode"] = effectiveCode;

        return View();
    }
}

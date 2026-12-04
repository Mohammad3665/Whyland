namespace Whyland.Web.Controllers;

/// <summary>The public contact page: how to reach the academy. The details are the same ones the footer prints until the contact SiteSetting group is wired to the database.</summary>
[Route("contact")]
public sealed class ContactController : Controller
{
    /// <summary>Renders the contact page.</summary>
    /// <returns>The resulting value.</returns>
    [HttpGet("")]
    public IActionResult Index() => View();
}

namespace Whyland.Web.Controllers;

/// <summary>
/// The public contact page (s13.1): how to reach the academy. The details are the same ones the
/// footer prints until the contact SiteSetting group is wired to the database (s12.3.3).
/// </summary>
[Route("contact")]
public sealed class ContactController : Controller
{
    /// <summary>Renders the contact page.</summary>
    [HttpGet("")]
    public IActionResult Index() => View();
}

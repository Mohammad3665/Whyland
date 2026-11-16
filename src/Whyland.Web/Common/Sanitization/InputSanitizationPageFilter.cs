using Microsoft.AspNetCore.Mvc.Filters;

namespace Whyland.Web.Common.Sanitization;

/// <summary>
/// Sanitizes the bound properties of the admin page models before their handler runs (s7.2.2).
/// </summary>
/// <remarks>
/// The admin forms post a form object (for example <c>Input.Description</c>) rather than action
/// arguments, so nothing in the MVC filter would see them. The page model is walked in place instead,
/// which is why marking an editor field with <see cref="RichTextAttribute"/> is all a page has to do.
/// </remarks>
/// <param name="sanitizer">The helper that cleans the values.</param>
public sealed class InputSanitizationPageFilter(InputSanitizer sanitizer) : IAsyncPageFilter
{
    /// <summary>Nothing to do when the handler is chosen.</summary>
    /// <param name="context">The handler selection.</param>
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    /// <summary>Cleans the page model, then runs the handler.</summary>
    /// <param name="context">The handler being executed.</param>
    /// <param name="next">The rest of the pipeline.</param>
    public async Task OnPageHandlerExecutionAsync(
        PageHandlerExecutingContext context,
        PageHandlerExecutionDelegate next)
    {
        if (IncomingRequest.HasUserPayload(context.HttpContext.Request))
            sanitizer.SanitizeModel(context.HandlerInstance);

        await next();
    }
}

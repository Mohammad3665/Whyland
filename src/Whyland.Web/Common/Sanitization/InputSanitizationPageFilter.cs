using Microsoft.AspNetCore.Mvc.Filters;

namespace Whyland.Web.Common.Sanitization;

/// <summary>Sanitizes the bound properties of the admin page models before their handler runs.</summary>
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

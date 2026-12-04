using Microsoft.AspNetCore.Mvc.Filters;

namespace Whyland.Web.Common.Sanitization;

/// <summary>Sanitizes the arguments of every controller action before the action runs.</summary>
/// <param name="sanitizer">The helper that cleans the values.</param>
public sealed class InputSanitizationFilter(InputSanitizer sanitizer) : IAsyncActionFilter
{
    /// <summary>Cleans the bound arguments, then continues the pipeline.</summary>
    /// <param name="context">The action being executed.</param>
    /// <param name="next">The rest of the pipeline.</param>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (IncomingRequest.HasUserPayload(context.HttpContext.Request))
        {
            foreach (var argument in context.ActionArguments.Keys.ToArray())
                context.ActionArguments[argument] = sanitizer.SanitizeValue(context.ActionArguments[argument]);
        }

        await next();
    }
}

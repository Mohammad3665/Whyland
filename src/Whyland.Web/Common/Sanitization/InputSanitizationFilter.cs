using Microsoft.AspNetCore.Mvc.Filters;

namespace Whyland.Web.Common.Sanitization;

/// <summary>
/// Sanitizes the arguments of every controller action before the action runs (s7.2.2, s15.1.5).
/// </summary>
/// <remarks>
/// Registered as a global filter, so a new action is covered without anyone remembering to call the
/// helper. It sits after model binding and validation: a sanitized value is only ever shorter than
/// what was validated, and every feature therefore keeps the same behaviour it had before.
/// </remarks>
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

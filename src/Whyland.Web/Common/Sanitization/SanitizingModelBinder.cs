using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Whyland.Web.Common.Sanitization;

/// <summary>
/// Binds a value with the framework's own binder and then cleans it (s7.2.2, s15.1.5).
/// </summary>
/// <remarks>
/// This is what reaches the parameters of a Razor Pages handler: the page filter sees the page model,
/// but a handler that takes its form as an argument (<c>OnPostCreateAsync([FromForm] FaqCommand)</c>)
/// binds that argument separately. Sanitizing here also means validation runs on the cleaned value.
/// </remarks>
/// <param name="inner">The binder that actually reads the request.</param>
/// <param name="sanitizer">The helper that cleans the bound value.</param>
public sealed class SanitizingModelBinder(IModelBinder inner, InputSanitizer sanitizer) : IModelBinder
{
    /// <summary>Binds the value, then reduces the text it holds.</summary>
    /// <param name="bindingContext">The binding operation.</param>
    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        await inner.BindModelAsync(bindingContext);

        if (!bindingContext.Result.IsModelSet)
            return;

        // A credential must keep the exact characters the user typed; the value is compared, never
        // rendered, so markup in it is not a risk.
        if (InputSanitizer.IsCredentialName(bindingContext.FieldName)
            || InputSanitizer.IsCredentialName(bindingContext.ModelName))
        {
            return;
        }

        switch (bindingContext.Result.Model)
        {
            case string text:
                // An editor field keeps its markup: the property says so with [RichText], which is
                // the same signal the page-model walk reads. Without this check every HTML field
                // would be reduced to plain text as it was bound, before any handler saw it.
                bindingContext.Result = ModelBindingResult.Success(
                    IsRichText(bindingContext.ModelMetadata)
                        ? sanitizer.SanitizeHtml(text)
                        : sanitizer.SanitizeText(text));
                break;

            case not null:
                // Walks the form object in place; classes outside the project's own input types are
                // left untouched by the helper.
                sanitizer.SanitizeModel(bindingContext.Result.Model);
                break;
        }
    }

    /// <summary>
    /// True when the bound member is an editor field, marked with <see cref="RichTextAttribute"/>,
    /// so its HTML is cleaned with the rich profile instead of being flattened to plain text.
    /// </summary>
    /// <param name="metadata">The metadata of the value being bound.</param>
    private static bool IsRichText(ModelMetadata metadata) =>
        metadata.ContainerType?.GetProperty(metadata.PropertyName ?? string.Empty)
            ?.IsDefined(typeof(RichTextAttribute), inherit: true) == true;
}

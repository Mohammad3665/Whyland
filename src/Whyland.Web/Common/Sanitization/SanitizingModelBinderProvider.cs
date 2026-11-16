using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Whyland.Web.Common.Sanitization;

/// <summary>
/// Wraps the framework binder for every value that carries user text, so a page handler argument is
/// cleaned exactly like an action argument (s7.2.2, s15.1.5).
/// </summary>
/// <remarks>
/// Only two shapes are wrapped: a <see cref="string"/>, and a class that belongs to this application
/// (a form object, a command). Files, collections of files, services, cancellation tokens and every
/// framework type keep their own binder, because sanitizing them would mean nothing at best and could
/// corrupt an upload at worst.
/// </remarks>
/// <param name="providers">
/// The full binder list this provider belongs to; the wrapper delegates to the other entries instead of
/// resolving a binder itself, which would call back into this provider forever.
/// </param>
public sealed class SanitizingModelBinderProvider(IList<IModelBinderProvider> providers)
    : IModelBinderProvider
{
    /// <summary>Returns the sanitizing binder for input text, or null to leave the type alone.</summary>
    /// <param name="context">The provider context for one model type.</param>
    /// <returns>The wrapping binder, or null.</returns>
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // A model bound by a binder someone asked for by type is already handled on purpose.
        if (context.BindingInfo.BinderType is not null || !CarriesUserText(context))
            return null;

        var inner = FindInnerBinder(context);
        if (inner is null)
            return null;

        return new SanitizingModelBinder(inner, context.Services.GetRequiredService<InputSanitizer>());
    }

    /// <summary>True when the model is text the browser sent, rather than infrastructure.</summary>
    /// <param name="context">The provider context for one model type.</param>
    private static bool CarriesUserText(ModelBinderProviderContext context)
    {
        var type = context.Metadata.ModelType;

        if (type == typeof(string))
            return true;

        // Bound from services, not from the request.
        if (context.BindingInfo.BindingSource == BindingSource.Services)
            return false;

        // An upload has bytes, not text; its name is handled by the storage service.
        if (typeof(IFormFile).IsAssignableFrom(type)
            || typeof(IFormFileCollection).IsAssignableFrom(type))
        {
            return false;
        }

        return InputSanitizer.CarriesUserInput(type);
    }

    /// <summary>Asks every other registered provider, in order, for the binder of this model.</summary>
    /// <param name="context">The provider context for one model type.</param>
    private IModelBinder? FindInnerBinder(ModelBinderProviderContext context)
    {
        for (var i = 0; i < providers.Count; i++)
        {
            if (ReferenceEquals(providers[i], this))
                continue;

            var binder = providers[i].GetBinder(context);
            if (binder is not null)
                return binder;
        }

        return null;
    }
}

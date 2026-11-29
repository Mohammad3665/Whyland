using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Ganss.Xss;
using Microsoft.AspNetCore.Http;

namespace Whyland.Web.Common.Sanitization;

/// <summary>
/// Cleans every value that arrives from a browser before it reaches a handler (s7.2.2, s15.1.5).
/// </summary>
/// <remarks>
/// Two profiles, one helper. <b>Plain text</b> is the default for anything the user types: tags are
/// removed while the words are kept, so a pasted "<c>&lt;b&gt;bold&lt;/b&gt;</c>" stores "bold" and a
/// pasted script stores nothing. <b>Rich HTML</b> is selected per property with
/// <see cref="RichTextAttribute"/> and keeps the subset of markup the admin editor produces, because
/// course descriptions and articles are meant to be rendered as markup on the public site.
/// <para>
/// The walk is bounded and cycle-safe: only this project's own input types are entered (form classes,
/// view models and the commands built from them), never framework or domain objects, so sanitizing a
/// page model cannot touch an entity that was loaded for display.
/// </para>
/// </remarks>
public sealed class InputSanitizer
{
    /// <summary>How deep the walk may descend into nested form objects.</summary>
    private const int MaxDepth = 8;

    /// <summary>The property walker is reflection-heavy, so each type's list is computed once.</summary>
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> WritableProperties = new();

    /// <summary>
    /// Properties whose value is a credential rather than content. Rewriting one would change what the
    /// user typed, so they are handed on untouched (their length and shape are validated elsewhere).
    /// </summary>
    private static readonly string[] CredentialNameFragments =
    [
        "password", "confirm", "code", "otp", "token", "ticket", "secret", "hash", "signature",
    ];

    private readonly HtmlSanitizer _plainText;
    private readonly HtmlSanitizer _richText;

    /// <summary>Creates the two profiles once, for the lifetime of the application.</summary>
    public InputSanitizer()
    {
        _plainText = CreatePlainTextSanitizer();
        _richText = CreateRichHtmlSanitizer();
    }

    /// <summary>Reduces a value to its text, dropping every tag it contains.</summary>
    /// <param name="value">The submitted value, or null when the field was not filled.</param>
    /// <returns>The value without markup, or null.</returns>
    public string? SanitizeText(string? value) =>
        string.IsNullOrEmpty(value) ? value : _plainText.Sanitize(value);

    /// <summary>Keeps the editor markup of an HTML field and removes everything unsafe.</summary>
    /// <param name="value">The submitted HTML, or null when the editor was empty.</param>
    /// <returns>The HTML restricted to the editor's allowlist, or null.</returns>
    public string? SanitizeHtml(string? value) =>
        string.IsNullOrEmpty(value) ? value : _richText.Sanitize(value);

    /// <summary>
    /// Sanitizes one bound value: a string is cleaned, a form object is walked in place, and anything
    /// else (numbers, files, framework types) is returned unchanged.
    /// </summary>
    /// <param name="value">The action argument or bound member.</param>
    /// <returns>The sanitized replacement for strings, otherwise the same instance.</returns>
    public object? SanitizeValue(object? value)
    {
        if (value is string text)
            return SanitizeText(text);

        if (value is not null && CarriesUserInput(value.GetType()))
            SanitizeObject(value, new HashSet<object>(ReferenceEqualityComparer.Instance), depth: 0);

        return value;
    }

    /// <summary>Walks a bound model (a page model or a form object) and sanitizes what it holds.</summary>
    /// <param name="model">The model the handler is about to read.</param>
    public void SanitizeModel(object? model)
    {
        if (model is not null)
            SanitizeObject(model, new HashSet<object>(ReferenceEqualityComparer.Instance), depth: 0);
    }

    /// <summary>The property walk, bounded and cycle-safe.</summary>
    /// <param name="model">The object to walk.</param>
    /// <param name="visited">The instances already seen, so a cycle cannot loop.</param>
    /// <param name="depth">How far the walk has descended.</param>
    private void SanitizeObject(object model, HashSet<object> visited, int depth)
    {
        if (depth > MaxDepth || !visited.Add(model))
            return;

        foreach (var property in WritableProperties.GetOrAdd(model.GetType(), FindWritableProperties))
        {
            if (IsCredentialName(property.Name))
                continue;

            var value = property.GetValue(model);

            switch (value)
            {
                case null:
                    break;

                case string text:
                    var cleaned = property.IsDefined(typeof(RichTextAttribute), inherit: true)
                        ? SanitizeHtml(text)
                        : SanitizeText(text);

                    if (!string.Equals(cleaned, text, StringComparison.Ordinal))
                        property.SetValue(model, cleaned);
                    break;

                // An upload is bytes, not text, and its own validation handles the name.
                case IFormFile:
                    break;

                case string?[] strings:
                    property.SetValue(model, strings.Select(SanitizeText).ToArray());
                    break;

                case IList list when list.GetType().IsGenericType
                                     && list.GetType().GetGenericArguments()[0] == typeof(string):
                    for (var index = 0; index < list.Count; index++)
                    {
                        if (list[index] is string item)
                            list[index] = SanitizeText(item);
                    }

                    break;

                case IEnumerable enumerable:
                    foreach (var item in enumerable)
                    {
                        if (item is not null && CarriesUserInput(item.GetType()))
                            SanitizeObject(item, visited, depth + 1);
                    }

                    break;

                default:
                    if (CarriesUserInput(value.GetType()))
                        SanitizeObject(value, visited, depth + 1);
                    break;
            }
        }
    }

    /// <summary>
    /// True when the name belongs to a credential, which must keep the exact value the user typed.
    /// </summary>
    /// <param name="name">A property or field name.</param>
    public static bool IsCredentialName(string? name) =>
        !string.IsNullOrEmpty(name)
        && CredentialNameFragments.Any(fragment =>
            name.Contains(fragment, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// True for the types this walk may enter: the form objects and view models of the web project and
    /// the commands built from them. Framework, domain and injected service objects are left alone.
    /// </summary>
    /// <param name="type">The type to test.</param>
    public static bool CarriesUserInput(Type type) =>
        !type.IsPointer
        && !type.IsAbstract
        && (type.Namespace?.StartsWith("Whyland.Web", StringComparison.Ordinal) == true
            || type.Namespace?.StartsWith("Whyland.Application.Features", StringComparison.Ordinal) == true);

    /// <summary>Collects the properties that can be read and written, ignoring indexers.</summary>
    /// <param name="type">The type to inspect.</param>
    private static PropertyInfo[] FindWritableProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanRead
                               && property.CanWrite
                               && property.GetIndexParameters().Length == 0)
            .ToArray();

    /// <summary>
    /// The plain-text profile: no tag and no attribute survives, while the words inside a harmless tag
    /// are kept. The contents of script and style elements are dropped, because they are code rather
    /// than text and would otherwise be stored as visible junk.
    /// </summary>
    private static HtmlSanitizer CreatePlainTextSanitizer()
    {
        var sanitizer = new HtmlSanitizer { KeepChildNodes = true };

        sanitizer.AllowedTags.Clear();
        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedCssProperties.Clear();
        sanitizer.AllowedClasses.Clear();
        sanitizer.AllowedSchemes.Clear();

        sanitizer.RemovingTag += (_, args) =>
        {
            if (args.Tag.LocalName is "script" or "style" or "noscript" or "template")
                args.Tag.InnerHtml = string.Empty;
        };

        return sanitizer;
    }

    /// <summary>
    /// The rich-HTML profile: the markup the admin editor can produce, with no scripts, no event
    /// handlers and no <c>javascript:</c> URLs. Images may carry a <c>data:image/…</c> source because
    /// the editor inlines a pasted picture that way, and nothing else may.
    /// </summary>
    private static HtmlSanitizer CreateRichHtmlSanitizer()
    {
        var sanitizer = new HtmlSanitizer { KeepChildNodes = true };

        var tags = new[]
        {
            "p", "br", "strong", "b", "em", "i", "u", "s", "strike", "sub", "sup", "mark",
            "h1", "h2", "h3", "h4", "h5", "h6",
            "ul", "ol", "li", "blockquote", "pre", "code", "hr",
            "a", "img", "figure", "figcaption",
            "table", "thead", "tbody", "tfoot", "tr", "td", "th", "caption", "colgroup", "col",
            "span", "div",
            "iframe", "video", "audio", "source",
        };

        sanitizer.AllowedTags.Clear();
        foreach (var tag in tags)
            sanitizer.AllowedTags.Add(tag);

        var attributes = new[]
        {
            "href", "title", "target", "rel", "src", "alt", "width", "height", "class", "dir", "style",
            "colspan", "rowspan", "start", "type", "controls", "poster", "preload", "loop", "muted",
            "allowfullscreen", "frameborder", "allow", "loading",
        };

        sanitizer.AllowedAttributes.Clear();
        foreach (var attribute in attributes)
            sanitizer.AllowedAttributes.Add(attribute);

        var cssProperties = new[]
        {
            "font-size", "font-family", "color", "background", "background-color", "text-align",
            "text-decoration", "text-indent", "line-height", "font-weight", "font-style",
            "direction", "vertical-align", "list-style", "list-style-type", "list-style-position",
            "width", "height", "max-width", "float",
            "margin", "margin-top", "margin-right", "margin-bottom", "margin-left",
            "padding", "padding-top", "padding-right", "padding-bottom", "padding-left",
            "border", "border-collapse", "border-width", "border-style", "border-color",
            "border-top", "border-right", "border-bottom", "border-left", "border-radius",
        };

        sanitizer.AllowedCssProperties.Clear();
        foreach (var property in cssProperties)
            sanitizer.AllowedCssProperties.Add(property);

        // A script is code, not prose: dropping the element but keeping its children would store the
        // function body as visible text in the middle of the description.
        sanitizer.RemovingTag += (_, args) =>
        {
            if (args.Tag.LocalName is "script" or "style" or "noscript" or "template")
                args.Tag.InnerHtml = string.Empty;
        };

        // The editor inserts a pasted picture as a data URL. Only an image source may use that scheme;
        // links and media keep the http/https/mailto/tel rules of the library.
        sanitizer.FilterUrl += (_, args) =>
        {
            if (args.Tag.LocalName.Equals("img", StringComparison.OrdinalIgnoreCase)
                && args.OriginalUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
            {
                args.SanitizedUrl = args.OriginalUrl;
            }
        };

        return sanitizer;
    }
}

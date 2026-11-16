namespace Whyland.Web.Common.Sanitization;

/// <summary>
/// Marks a model property whose value is HTML written in one of the admin rich-text editors, so the
/// request sanitizer keeps the formatting instead of reducing it to plain text (s7.2.2, s15.1.5).
/// </summary>
/// <remarks>
/// Without this attribute every string is treated as plain text: tags are stripped and only the text
/// remains, which is the right answer for names, excerpts, slugs and settings. The attribute is
/// deliberately rare — a field only earns it when a person edits it in the HTML editor and the result
/// is rendered as markup on the public site.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class RichTextAttribute : Attribute;

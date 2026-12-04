namespace Whyland.Web.Common.Sanitization;

/// <summary>Marks a model property whose value is HTML written in one of the admin rich-text editors, so the request sanitizer keeps the formatting instead of reducing it to plain text.</summary>
[AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
public sealed class RichTextAttribute : Attribute;

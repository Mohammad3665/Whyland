namespace Whyland.Application.Features.Admin.EditorImages;

/// <summary>
/// Stores one image picked or pasted into an admin rich-text editor and returns the URL to insert.
/// </summary>
/// <param name="Content">The uploaded bytes.</param>
/// <param name="FileName">Original file name, used to check the extension.</param>
/// <param name="ContentType">Declared content type, when the transport provides one.</param>
/// <param name="Length">Declared length, re-checked against the bytes actually read.</param>
public sealed record UploadEditorImageCommand(
    Stream Content,
    string FileName,
    string? ContentType,
    long Length) : ICommand<string>;

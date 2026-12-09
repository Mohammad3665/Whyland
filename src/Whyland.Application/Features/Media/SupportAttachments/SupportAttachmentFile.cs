namespace Whyland.Application.Features.Media.SupportAttachments;

/// <summary>Authorized stream and download metadata for a protected support ticket attachment.</summary>
/// <param name="Content">Open file stream.</param>
/// <param name="FileName">Sanitized download file name.</param>
/// <param name="ContentType">Verified MIME content type.</param>
public sealed record SupportAttachmentFile(
    Stream Content,
    string FileName,
    string ContentType);

namespace Whyland.Application.Features.Support;

/// <summary>One uploaded file stream handed from a controller or page model to a support ticket command without coupling Application to ASP.NET Core.</summary>
/// <param name="Content">Readable file stream.</param>
/// <param name="FileName">Original file name sent by the browser.</param>
/// <param name="ContentType">Declared MIME content type, if any.</param>
/// <param name="Length">Declared byte length.</param>
public sealed record TicketAttachmentUpload(
    Stream Content,
    string FileName,
    string? ContentType,
    long Length);

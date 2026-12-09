namespace Whyland.Domain.Model.Support.Ticket.ValueObjects;

/// <summary>Validated file metadata passed into the <c>Ticket</c> aggregate when creating a message with stored attachments.</summary>
/// <param name="FileName">The sanitized display file name.</param>
/// <param name="StoragePath">The server-generated protected storage key.</param>
/// <param name="ContentType">The verified MIME content type.</param>
/// <param name="Size">The stored file size in bytes.</param>
public sealed record NewTicketAttachment(
    string FileName,
    string StoragePath,
    string ContentType,
    long Size);

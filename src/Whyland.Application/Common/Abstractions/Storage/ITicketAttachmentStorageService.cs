namespace Whyland.Application.Common.Abstractions.Storage;

/// <summary>Stores and streams protected support-ticket attachments (images and PDFs) after verifying size, extension, and binary file signatures.</summary>
public interface ITicketAttachmentStorageService
{
    /// <summary>Validates the uploaded stream against support limits and binary magic bytes, then stores it under protected disk storage.</summary>
    /// <param name="content">Uploaded file stream.</param>
    /// <param name="fileName">Browser-supplied file name.</param>
    /// <param name="contentType">Declared MIME content type, if any.</param>
    /// <param name="contentLength">Declared byte length.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Stored file metadata, or a localized storage/validation error.</returns>
    Task<Result<StoredFile>> SaveAsync(
        Stream content,
        string fileName,
        string? contentType,
        long contentLength,
        CancellationToken ct = default);

    /// <summary>Deletes a previously stored support attachment from disk. Missing files are treated as already deleted.</summary>
    /// <param name="storagePath">Protected storage key returned by <see cref="SaveAsync"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success, or a storage failure.</returns>
    Task<Result> DeleteAsync(string storagePath, CancellationToken ct = default);

    /// <summary>Opens a stored support attachment for streaming after the caller has authorized access.</summary>
    /// <param name="storagePath">Protected storage key returned by <see cref="SaveAsync"/>.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Open file stream and byte length.</returns>
    Task<Result<VideoFileStream>> OpenAsync(string storagePath, CancellationToken ct = default);

    /// <summary>Sanitizes an untrusted browser file name into a safe display name without directory segments or control characters.</summary>
    /// <param name="fileName">Raw file name.</param>
    /// <returns>Sanitized display file name.</returns>
    string SanitizeFileName(string? fileName);
}

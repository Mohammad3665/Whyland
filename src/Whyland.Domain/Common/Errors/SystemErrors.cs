using Whyland.Domain.Common.Errors;

namespace Whyland.Domain.Common.Errors;

/// <summary>Failures that belong to no aggregate because they come from the surrounding infrastructure — delivery, storage.</summary>
public static class SystemErrors
{
    /// <summary>A message did not reach the SMS provider, so anything depending on it (an OTP) was not delivered. Retryable; the caller still governs the resend cooldown.</summary>
    /// <returns>The error for a message the provider did not send.</returns>
    public static DomainError SmsNotSent() =>
        DomainError.For("System", nameof(SmsNotSent), ErrorType.Unexpected);

    /// <summary>The uploaded file is not an image the storage layer accepts: an unsupported extension or format, a mismatched signature, or dimensions beyond the configured limits.</summary>
    /// <returns>The error for a file that is not a usable image.</returns>
    public static DomainError InvalidImage() =>
        DomainError.For("System", nameof(InvalidImage), ErrorType.Validation);

    /// <summary>The upload is larger than the configured ceiling.</summary>
    /// <returns>The error for an image beyond the size limit.</returns>
    public static DomainError ImageTooLarge() =>
        DomainError.For("System", nameof(ImageTooLarge), ErrorType.Validation);

    /// <summary>The image could not be written or removed; retryable and masked behind a generic message.</summary>
    /// <returns>The error saying the image could not be stored.</returns>
    public static DomainError ImageStorageFailed() =>
        DomainError.For("System", nameof(ImageStorageFailed), ErrorType.Unexpected);

    /// <summary>The uploaded file is not an MP4 video the storage layer accepts: a different extension, a signature that is not an MP4 container, or an unreadable video header.</summary>
    /// <returns>The error for a file that is not a usable video.</returns>
    public static DomainError InvalidVideo() =>
        DomainError.For("System", nameof(InvalidVideo), ErrorType.Validation);

    /// <summary>The video upload is larger than the configured ceiling.</summary>
    /// <returns>The error for a video beyond the size limit.</returns>
    public static DomainError VideoTooLarge() =>
        DomainError.For("System", nameof(VideoTooLarge), ErrorType.Validation);

    /// <summary>The video file could not be written, opened or removed; masked behind a generic message.</summary>
    /// <returns>The error saying the video could not be stored.</returns>
    public static DomainError VideoStorageFailed() =>
        DomainError.For("System", nameof(VideoStorageFailed), ErrorType.Unexpected);

    /// <summary>The uploaded file is not a document the storage layer accepts: an extension outside the configured allow-list, or a signature that contradicts the declared kind of file.</summary>
    /// <returns>The error for a file type the attachments do not allow.</returns>
    public static DomainError AttachmentNotAllowed() =>
        DomainError.For("System", nameof(AttachmentNotAllowed), ErrorType.Validation);

    /// <summary>The attachment is larger than the configured ceiling.</summary>
    /// <returns>The error for an attachment beyond the size limit.</returns>
    public static DomainError AttachmentTooLarge() =>
        DomainError.For("System", nameof(AttachmentTooLarge), ErrorType.Validation);

    /// <summary>The attachment file could not be written, opened or removed; masked behind a generic message.</summary>
    /// <returns>The error saying the attachment could not be stored.</returns>
    public static DomainError AttachmentStorageFailed() =>
        DomainError.For("System", nameof(AttachmentStorageFailed), ErrorType.Unexpected);
}

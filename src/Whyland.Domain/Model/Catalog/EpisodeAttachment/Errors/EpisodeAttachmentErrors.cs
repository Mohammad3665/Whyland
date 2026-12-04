using Whyland.Domain.Common.Errors;

using EpisodeAttachmentEntity = Whyland.Domain.Model.Catalog.EpisodeAttachment.Entities.EpisodeAttachment;

namespace Whyland.Domain.Model.Catalog.EpisodeAttachment.Errors;

/// <summary>Every failure the <see cref="EpisodeAttachmentEntity"/> aggregate can report, including the ones raised by the handlers that store, remove or read the file.</summary>
public static class EpisodeAttachmentErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The stored file is empty, so there is nothing to download.</summary>
    /// <returns>The error for dimensions outside the allowed range.</returns>
    public static DomainError InvalidSize() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(InvalidSize), ErrorType.Validation, field: "Size");

    /// <summary>No attachment exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(long id) =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The episode already holds the configured maximum number of attachments.</summary>
    /// <param name="episodeId">The episode whose limit was reached.</param>
    /// <param name="max">The configured maximum.</param>
    /// <returns>The error for a limit that was exhausted.</returns>
    public static DomainError LimitReached(long episodeId, int max) =>
        DomainError.For<EpisodeAttachmentEntity>(
            nameof(LimitReached), ErrorType.Validation, field: null, ("EpisodeId", episodeId), ("Max", max));

    /// <summary>The caller may not download this attachment: attachments never inherit the free-preview exemption, so a protected one demands the course itself.</summary>
    /// <returns>The error for a caller who may not perform the action.</returns>
    public static DomainError AccessDenied() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(AccessDenied), ErrorType.Forbidden);

    /// <summary>The uploaded file extension is not on the configured allow-list.</summary>
    /// <param name="extension">The extension that was refused.</param>
    /// <returns>The error for a file extension the store does not accept.</returns>
    public static DomainError InvalidExtension(string extension) =>
        DomainError.For<EpisodeAttachmentEntity>(
            nameof(InvalidExtension), ErrorType.Validation, field: "File", ("Extension", extension));

    /// <summary>The uploaded file is larger than the configured maximum.</summary>
    /// <param name="max">The configured maximum in bytes.</param>
    /// <returns>The error for a file beyond the size limit.</returns>
    public static DomainError FileTooLarge(long max) =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(FileTooLarge), ErrorType.Validation, field: "File", ("Max", max));

    /// <summary>The attachment metadata could not be persisted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The attachment could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be deleted.</returns>
    public static DomainError DeleteFailed() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(DeleteFailed), ErrorType.Unexpected);

    /// <summary>The attachment could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>The episode this attachment belongs to is still in the trash, so restoring the file alone would leave a live download under a hidden episode.</summary>
    /// <returns>The error saying the episode is still in the trash.</returns>
    public static DomainError EpisodeNotRestored() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(EpisodeNotRestored), ErrorType.Validation);

    /// <summary>The attachment could not be hard-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The attachments could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The file could not be stored (infrastructure failure); masked behind a generic message.</summary>
    /// <returns>The error saying the upload failed.</returns>
    public static DomainError UploadFailed() =>
        DomainError.For<EpisodeAttachmentEntity>(nameof(UploadFailed), ErrorType.Unexpected);
}

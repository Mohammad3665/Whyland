using Whyland.Domain.Common.Errors;

using EpisodeEntity = Whyland.Domain.Model.Catalog.Episode.Entities.Episode;

namespace Whyland.Domain.Model.Catalog.Episode.Errors;

/// <summary>Every failure the <see cref="EpisodeEntity"/> aggregate can report, including the ones raised by the handlers that save, upload media for, or read it.</summary>
public static class EpisodeErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<EpisodeEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<EpisodeEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The specified field carries a negative value where only zero or above is allowed.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a value below zero.</returns>
    public static DomainError GreaterThanOrEqualToZero(string field) =>
        DomainError.For<EpisodeEntity>(nameof(GreaterThanOrEqualToZero), ErrorType.Validation, field: field);

    /// <summary>No episode exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(long id) =>
        DomainError.For<EpisodeEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The episode still carries downloadable attachments, so deleting it would orphan them.</summary>
    /// <param name="id">The identifier of the episode that was refused.</param>
    /// <returns>The error saying the episode still has attachments.</returns>
    public static DomainError HasAttachments(long id) =>
        DomainError.For<EpisodeEntity>(nameof(HasAttachments), ErrorType.Validation, field: null, ("Id", id));

    /// <summary>The video key handed to the aggregate is missing.</summary>
    /// <returns>The error for a missing video.</returns>
    public static DomainError VideoRequired() =>
        DomainError.For<EpisodeEntity>(nameof(VideoRequired), ErrorType.Validation, field: "Video");

    /// <summary>The video container reported no usable duration, or one outside the accepted range.</summary>
    /// <returns>The error for a video outside the allowed duration.</returns>
    public static DomainError InvalidVideoDuration() =>
        DomainError.For<EpisodeEntity>(nameof(InvalidVideoDuration), ErrorType.Validation, field: "Duration");

    /// <summary>The external video link is not an absolute http(s) URL.</summary>
    /// <returns>The error for a malformed video link.</returns>
    public static DomainError InvalidVideoUrl() =>
        DomainError.For<EpisodeEntity>(nameof(InvalidVideoUrl), ErrorType.Validation, field: "Video");

    /// <summary>The episode could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<EpisodeEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The episode could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<EpisodeEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The episode could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<EpisodeEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The episode could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<EpisodeEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>The section this episode belongs to is still in the trash, so the episode has nowhere live to return to.</summary>
    /// <returns>The error saying the parent section is still in the trash.</returns>
    public static DomainError SectionNotRestored() =>
        DomainError.For<EpisodeEntity>(nameof(SectionNotRestored), ErrorType.Validation);

    /// <summary>The episode could not be hard-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<EpisodeEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The episodes could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<EpisodeEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The new display order could not be persisted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the new order could not be saved.</returns>
    public static DomainError ReorderFailed() =>
        DomainError.For<EpisodeEntity>(nameof(ReorderFailed), ErrorType.Unexpected);

    /// <summary>The caller may not watch this episode: an unauthenticated caller for a protected video, an account without the course or content-management permission.</summary>
    /// <returns>The error for a caller who may not perform the action.</returns>
    public static DomainError AccessDenied() =>
        DomainError.For<EpisodeEntity>(nameof(AccessDenied), ErrorType.Forbidden);

    /// <summary>The uploaded video was rejected by the storage validation.</summary>
    /// <param name="reason">The reason code reported by the storage layer.</param>
    /// <returns>The error for a video the store refused.</returns>
    public static DomainError VideoRejected(string reason) =>
        DomainError.For<EpisodeEntity>(nameof(VideoRejected), ErrorType.Validation, field: "Video", ("Reason", reason));

    /// <summary>The video file could not be stored (infrastructure failure); masked behind a generic message.</summary>
    /// <returns>The error saying the video could not be uploaded.</returns>
    public static DomainError VideoUploadFailed() =>
        DomainError.For<EpisodeEntity>(nameof(VideoUploadFailed), ErrorType.Unexpected);

    /// <summary>The stored video could not be removed (infrastructure failure); masked behind a generic message.</summary>
    /// <returns>The error saying the video could not be deleted.</returns>
    public static DomainError VideoDeleteFailed() =>
        DomainError.For<EpisodeEntity>(nameof(VideoDeleteFailed), ErrorType.Unexpected);
}

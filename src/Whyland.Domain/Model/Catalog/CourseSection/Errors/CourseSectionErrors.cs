using Whyland.Domain.Common.Errors;

using CourseSectionEntity = Whyland.Domain.Model.Catalog.CourseSection.Entities.CourseSection;

namespace Whyland.Domain.Model.Catalog.CourseSection.Errors;

/// <summary>Every failure the <see cref="CourseSectionEntity"/> aggregate can report, including the ones raised by the handlers that save or read it.</summary>
public static class CourseSectionErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<CourseSectionEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<CourseSectionEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The specified field carries a negative value where only zero or above is allowed.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a value below zero.</returns>
    public static DomainError GreaterThanOrEqualToZero(string field) =>
        DomainError.For<CourseSectionEntity>(nameof(GreaterThanOrEqualToZero), ErrorType.Validation, field: field);

    /// <summary>No section exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(CourseSectionId id) =>
        DomainError.For<CourseSectionEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The section still contains episodes, so deleting it would orphan them.</summary>
    /// <param name="id">The identifier of the section that was refused.</param>
    /// <returns>The error saying the section still has episodes.</returns>
    public static DomainError HasEpisodes(CourseSectionId id) =>
        DomainError.For<CourseSectionEntity>(nameof(HasEpisodes), ErrorType.Validation, field: null, ("Id", id));

    /// <summary>The section could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<CourseSectionEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The section could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<CourseSectionEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The section could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<CourseSectionEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The section could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<CourseSectionEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>The course this section belongs to is still in the trash, so restoring the section alone would leave a live curriculum under a hidden course.</summary>
    /// <returns>The error saying the course is still in the trash.</returns>
    public static DomainError CourseNotRestored() =>
        DomainError.For<CourseSectionEntity>(nameof(CourseNotRestored), ErrorType.Validation);

    /// <summary>The section could not be hard-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<CourseSectionEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The sections could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<CourseSectionEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The new display order could not be persisted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the new order could not be saved.</returns>
    public static DomainError ReorderFailed() =>
        DomainError.For<CourseSectionEntity>(nameof(ReorderFailed), ErrorType.Unexpected);
}

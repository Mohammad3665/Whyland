using Whyland.Domain.Common.Errors;

using CourseFaqEntity = Whyland.Domain.Model.Catalog.CourseFaq.Entities.CourseFaq;

namespace Whyland.Domain.Model.Catalog.CourseFaq.Errors;

/// <summary>Every failure the <see cref="CourseFaqEntity"/> aggregate can report, including the ones raised by the handlers that save or read it.</summary>
public static class CourseFaqErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<CourseFaqEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<CourseFaqEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The specified field carries a negative value where only zero or above is allowed.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a value below zero.</returns>
    public static DomainError GreaterThanOrEqualToZero(string field) =>
        DomainError.For<CourseFaqEntity>(nameof(GreaterThanOrEqualToZero), ErrorType.Validation, field: field);

    /// <summary>No course FAQ exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(CourseFaqId id) =>
        DomainError.For<CourseFaqEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The course FAQ could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<CourseFaqEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The course FAQ could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<CourseFaqEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The course FAQ could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<CourseFaqEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The course question could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<CourseFaqEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>The course this question belongs to is still in the trash.</summary>
    /// <returns>The error saying the course is still in the trash.</returns>
    public static DomainError CourseNotRestored() =>
        DomainError.For<CourseFaqEntity>(nameof(CourseNotRestored), ErrorType.Validation);

    /// <summary>The question could not be hard-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<CourseFaqEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The course FAQs could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<CourseFaqEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The new display order could not be persisted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the new order could not be saved.</returns>
    public static DomainError ReorderFailed() =>
        DomainError.For<CourseFaqEntity>(nameof(ReorderFailed), ErrorType.Unexpected);
}

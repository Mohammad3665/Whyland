using Whyland.Domain.Common.Errors;
using FaqEntity = Whyland.Domain.Model.Content.Faq.Entities.Faq;

namespace Whyland.Domain.Model.Content.Faq.Errors;

/// <summary>Every failure the <see cref="Faq"/> aggregate can report, including the ones raised by the handlers that save or read it.</summary>
public static class FaqErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<FaqEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<FaqEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The specified field carries a negative value where only zero or above is allowed.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a value below zero.</returns>
    public static DomainError GreaterThanOrEqualToZero(string field) =>
        DomainError.For<FaqEntity>(nameof(GreaterThanOrEqualToZero), ErrorType.Validation, field: field);

    /// <summary>No FAQ exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(FaqId id) =>
        DomainError.For<FaqEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>No FAQ exists with the given title.</summary>
    /// <param name="title">The title that was looked up.</param>
    /// <returns>The not-found error for the title.</returns>
    public static DomainError NotFoundByTitle(string title) =>
        DomainError.For<FaqEntity>(nameof(NotFoundByTitle), ErrorType.NotFound, field: null, ("Title", title));

    /// <summary>The FAQ could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<FaqEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The FAQ could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<FaqEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The FAQ could not be soft-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<FaqEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The FAQ could not be restored from the trash (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<FaqEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>The FAQ could not be hard-deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<FaqEntity>(nameof(PurgeFailed), ErrorType.Validation);

    /// <summary>The FAQs could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<FaqEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The new display order could not be persisted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the new order could not be saved.</returns>
    public static DomainError ReorderFailed() =>
        DomainError.For<FaqEntity>(nameof(ReorderFailed), ErrorType.Unexpected);
}

using Whyland.Domain.Common.Errors;
using Whyland.Domain.Model.Support.TicketTopic.Identifiers;
using TicketTopicEntity = Whyland.Domain.Model.Support.TicketTopic.Entities.TicketTopic;

namespace Whyland.Domain.Model.Support.TicketTopic.Errors;

/// <summary>Domain and application errors scoped to <see cref="TicketTopicEntity"/>.</summary>
public static class TicketTopicErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<TicketTopicEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed character count.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<TicketTopicEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The specified numeric field must be zero or greater.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The validation error.</returns>
    public static DomainError GreaterThanOrEqualToZero(string field) =>
        DomainError.For<TicketTopicEntity>(nameof(GreaterThanOrEqualToZero), ErrorType.Validation, field: field);

    /// <summary>The supplied priority value is not a defined member of <c>TicketPriority</c>.</summary>
    /// <returns>The validation error.</returns>
    public static DomainError InvalidPriority() =>
        DomainError.For<TicketTopicEntity>(nameof(InvalidPriority), ErrorType.Validation, field: nameof(TicketTopicEntity.Priority));

    /// <summary>Another live topic in the same department already uses the same title.</summary>
    /// <param name="title">The duplicate topic title.</param>
    /// <returns>The conflict error.</returns>
    public static DomainError DuplicateTitle(string title) =>
        DomainError.For<TicketTopicEntity>(nameof(DuplicateTitle), ErrorType.Conflict, field: nameof(TicketTopicEntity.Title), ("Title", title));

    /// <summary>No topic exists with the requested identifier.</summary>
    /// <param name="id">The topic identifier that was looked up.</param>
    /// <returns>The not-found error.</returns>
    public static DomainError NotFound(TicketTopicId id) =>
        DomainError.For<TicketTopicEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The selected topic is inactive or does not belong to the chosen department.</summary>
    /// <returns>The validation error.</returns>
    public static DomainError InvalidForDepartment() =>
        DomainError.For<TicketTopicEntity>(nameof(InvalidForDepartment), ErrorType.Validation);

    /// <summary>A topic that still owns open (non-closed) tickets cannot be soft-deleted.</summary>
    /// <returns>The conflict error.</returns>
    public static DomainError HasOpenTickets() =>
        DomainError.For<TicketTopicEntity>(nameof(HasOpenTickets), ErrorType.Conflict);

    /// <summary>A topic that is referenced by tickets cannot be permanently purged.</summary>
    /// <returns>The conflict error.</returns>
    public static DomainError InUse() =>
        DomainError.For<TicketTopicEntity>(nameof(InUse), ErrorType.Conflict);

    /// <summary>Creating the topic failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<TicketTopicEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>Updating the topic failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<TicketTopicEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>Saving the drag &amp; drop display order failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError ReorderFailed() =>
        DomainError.For<TicketTopicEntity>(nameof(ReorderFailed), ErrorType.Unexpected);

    /// <summary>Soft-deleting the topic failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<TicketTopicEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>Restoring the topic failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<TicketTopicEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>Purging the topic failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<TicketTopicEntity>(nameof(PurgeFailed), ErrorType.Unexpected);

    /// <summary>Reading the topic list failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<TicketTopicEntity>(nameof(ListFailed), ErrorType.Unexpected);
}

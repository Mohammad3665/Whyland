using Whyland.Domain.Common.Errors;
using Whyland.Domain.Model.Support.Ticket.Identifiers;
using TicketEntity = Whyland.Domain.Model.Support.Ticket.Entities.Ticket;

namespace Whyland.Domain.Model.Support.Ticket.Errors;

/// <summary>Domain and application errors scoped to <see cref="TicketEntity"/>.</summary>
public static class TicketErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<TicketEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed character count.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<TicketEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The supplied priority value is not a defined member of <c>TicketPriority</c>.</summary>
    /// <returns>The validation error.</returns>
    public static DomainError InvalidPriority() =>
        DomainError.For<TicketEntity>(nameof(InvalidPriority), ErrorType.Validation, field: nameof(TicketEntity.Priority));

    /// <summary>No ticket exists with the requested identifier.</summary>
    /// <param name="id">The ticket identifier that was looked up.</param>
    /// <returns>The not-found error.</returns>
    public static DomainError NotFound(TicketId id) =>
        DomainError.For<TicketEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The caller does not own this ticket and may not act as its customer.</summary>
    /// <returns>The forbidden error.</returns>
    public static DomainError NotOwner() =>
        DomainError.For<TicketEntity>(nameof(NotOwner), ErrorType.Forbidden);

    /// <summary>The operation is not allowed because the ticket is closed.</summary>
    /// <returns>The conflict error.</returns>
    public static DomainError Closed() =>
        DomainError.For<TicketEntity>(nameof(Closed), ErrorType.Conflict);

    /// <summary>The ticket is already closed.</summary>
    /// <returns>The conflict error.</returns>
    public static DomainError AlreadyClosed() =>
        DomainError.For<TicketEntity>(nameof(AlreadyClosed), ErrorType.Conflict);

    /// <summary>The closed ticket has passed its reopen window; the customer must open a new ticket.</summary>
    /// <param name="days">The configured reopen window in days.</param>
    /// <returns>The conflict error.</returns>
    public static DomainError ReopenWindowExpired(int days) =>
        DomainError.For<TicketEntity>(nameof(ReopenWindowExpired), ErrorType.Conflict, field: null, ("Days", days));

    /// <summary>The selected target department and topic are identical to the ticket's current ones.</summary>
    /// <returns>The validation error.</returns>
    public static DomainError SameDepartmentAndTopic() =>
        DomainError.For<TicketEntity>(nameof(SameDepartmentAndTopic), ErrorType.Validation);

    /// <summary>Creating the ticket failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<TicketEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>Updating or replying to the ticket failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<TicketEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>Soft-deleting the ticket failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<TicketEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>Restoring the ticket failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<TicketEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>Purging the ticket failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<TicketEntity>(nameof(PurgeFailed), ErrorType.Unexpected);

    /// <summary>Reading the ticket list or conversation failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<TicketEntity>(nameof(ListFailed), ErrorType.Unexpected);
}

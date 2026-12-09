using Whyland.Domain.Common.Errors;
using Whyland.Domain.Model.Support.TicketDepartment.Identifiers;
using TicketDepartmentEntity = Whyland.Domain.Model.Support.TicketDepartment.Entities.TicketDepartment;

namespace Whyland.Domain.Model.Support.TicketDepartment.Errors;

/// <summary>Domain and application errors scoped to <see cref="TicketDepartmentEntity"/>.</summary>
public static class TicketDepartmentErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<TicketDepartmentEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed character count.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<TicketDepartmentEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The specified numeric field must be zero or greater.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The validation error.</returns>
    public static DomainError GreaterThanOrEqualToZero(string field) =>
        DomainError.For<TicketDepartmentEntity>(nameof(GreaterThanOrEqualToZero), ErrorType.Validation, field: field);

    /// <summary>Another live department already uses the same name.</summary>
    /// <param name="name">The duplicate department name.</param>
    /// <returns>The conflict error.</returns>
    public static DomainError DuplicateName(string name) =>
        DomainError.For<TicketDepartmentEntity>(nameof(DuplicateName), ErrorType.Conflict, field: nameof(TicketDepartmentEntity.Name), ("Name", name));

    /// <summary>No department exists with the requested identifier.</summary>
    /// <param name="id">The department identifier that was looked up.</param>
    /// <returns>The not-found error.</returns>
    public static DomainError NotFound(TicketDepartmentId id) =>
        DomainError.For<TicketDepartmentEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The selected department is inactive and cannot accept new or transferred tickets.</summary>
    /// <returns>The validation error.</returns>
    public static DomainError Inactive() =>
        DomainError.For<TicketDepartmentEntity>(nameof(Inactive), ErrorType.Validation);

    /// <summary>A department that still owns open (non-closed) tickets cannot be soft-deleted.</summary>
    /// <returns>The conflict error.</returns>
    public static DomainError HasOpenTickets() =>
        DomainError.For<TicketDepartmentEntity>(nameof(HasOpenTickets), ErrorType.Conflict);

    /// <summary>A department that still owns topics or tickets cannot be permanently purged.</summary>
    /// <returns>The conflict error.</returns>
    public static DomainError InUse() =>
        DomainError.For<TicketDepartmentEntity>(nameof(InUse), ErrorType.Conflict);

    /// <summary>Creating the department failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<TicketDepartmentEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>Updating the department failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<TicketDepartmentEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>Saving the drag &amp; drop display order failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError ReorderFailed() =>
        DomainError.For<TicketDepartmentEntity>(nameof(ReorderFailed), ErrorType.Unexpected);

    /// <summary>Soft-deleting the department failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<TicketDepartmentEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>Restoring the department failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<TicketDepartmentEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>Purging the department failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<TicketDepartmentEntity>(nameof(PurgeFailed), ErrorType.Unexpected);

    /// <summary>Reading the department list failed due to an unexpected persistence error.</summary>
    /// <returns>The masked unexpected error.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<TicketDepartmentEntity>(nameof(ListFailed), ErrorType.Unexpected);
}

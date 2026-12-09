using Whyland.Domain.Common.Errors;
using Whyland.Domain.Model.Support.TicketAttachment.Identifiers;
using TicketAttachmentEntity = Whyland.Domain.Model.Support.TicketAttachment.Entities.TicketAttachment;

namespace Whyland.Domain.Model.Support.TicketAttachment.Errors;

/// <summary>Domain and application errors scoped to <see cref="TicketAttachmentEntity"/>.</summary>
public static class TicketAttachmentErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<TicketAttachmentEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed character count.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<TicketAttachmentEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The file size must be greater than zero.</summary>
    /// <returns>The validation error.</returns>
    public static DomainError InvalidSize() =>
        DomainError.For<TicketAttachmentEntity>(nameof(InvalidSize), ErrorType.Validation, field: nameof(TicketAttachmentEntity.Size));

    /// <summary>No ticket attachment exists with the requested identifier.</summary>
    /// <param name="id">The attachment identifier that was looked up.</param>
    /// <returns>The not-found error.</returns>
    public static DomainError NotFound(TicketAttachmentId id) =>
        DomainError.For<TicketAttachmentEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The caller is neither the ticket owner nor authorized support staff.</summary>
    /// <returns>The forbidden error.</returns>
    public static DomainError AccessDenied() =>
        DomainError.For<TicketAttachmentEntity>(nameof(AccessDenied), ErrorType.Forbidden);
}

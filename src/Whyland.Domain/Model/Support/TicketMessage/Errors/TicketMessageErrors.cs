using Whyland.Domain.Common.Errors;
using TicketMessageEntity = Whyland.Domain.Model.Support.TicketMessage.Entities.TicketMessage;

namespace Whyland.Domain.Model.Support.TicketMessage.Errors;

/// <summary>Domain errors scoped to <see cref="TicketMessageEntity"/>.</summary>
public static class TicketMessageErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<TicketMessageEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed character count.</param>
    /// <returns>The validation error.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<TicketMessageEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>More attachments were supplied for one message than the domain limit permits.</summary>
    /// <param name="max">The maximum number of attachments per message.</param>
    /// <returns>The validation error.</returns>
    public static DomainError TooManyAttachments(int max) =>
        DomainError.For<TicketMessageEntity>(nameof(TooManyAttachments), ErrorType.Validation, field: null, ("Max", max));

    /// <summary>System timeline messages cannot carry file attachments.</summary>
    /// <returns>The validation error.</returns>
    public static DomainError SystemMessageCannotHaveAttachments() =>
        DomainError.For<TicketMessageEntity>(nameof(SystemMessageCannotHaveAttachments), ErrorType.Validation);
}

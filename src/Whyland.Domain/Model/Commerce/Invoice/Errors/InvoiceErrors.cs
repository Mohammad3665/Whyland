using Whyland.Domain.Common.Errors;

using InvoiceEntity = Whyland.Domain.Model.Commerce.Invoice.Entities.Invoice;

namespace Whyland.Domain.Model.Commerce.Invoice.Errors;

/// <summary>Every failure the <see cref="InvoiceEntity"/> aggregate can report, including the ones raised by the handlers that read it.</summary>
public static class InvoiceErrors
{
    /// <summary>No invoice with that identifier belongs to the account. The same failure answers an identifier that does not exist and one that belongs to someone else, so a guess discloses nothing.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(InvoiceId id) =>
        DomainError.For<InvoiceEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The invoice could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the read failed.</returns>
    public static DomainError ReadFailed() =>
        DomainError.For<InvoiceEntity>(nameof(ReadFailed), ErrorType.Unexpected);

    /// <summary>The invoice list could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<InvoiceEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>An invoice without a single line has nothing to document.</summary>
    /// <returns>The error for an empty value.</returns>
    public static DomainError Empty() =>
        DomainError.For<InvoiceEntity>(nameof(Empty), ErrorType.Validation);

    /// <summary>The invoice number, the customer or one of the money amounts is not usable.</summary>
    /// <returns>The error for a malformed definition.</returns>
    public static DomainError InvalidDefinition() =>
        DomainError.For<InvoiceEntity>(nameof(InvalidDefinition), ErrorType.Validation);
}

namespace Whyland.Domain.Model.Support.TicketAttachment.Identifiers;

/// <summary>Strongly-typed primary key of a <c>TicketAttachment</c> row.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct TicketAttachmentId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a raw key value coming from a route, query result, or request payload.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The strongly-typed identifier.</returns>
    public static TicketAttachmentId From(long value) => new(value);
}

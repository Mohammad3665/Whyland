namespace Whyland.Domain.Model.Support.Ticket.Identifiers;

/// <summary>Strongly-typed primary key of a <c>Ticket</c> aggregate; also used as the non-enumerable route key.</summary>
/// <param name="Value">The GUID generated when the ticket is created.</param>
public readonly record struct TicketId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a raw GUID value coming from a route, query result, or request payload.</summary>
    /// <param name="value">The raw GUID value.</param>
    /// <returns>The strongly-typed identifier.</returns>
    public static TicketId From(Guid value) => new(value);
}

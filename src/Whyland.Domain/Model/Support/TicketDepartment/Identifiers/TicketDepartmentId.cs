namespace Whyland.Domain.Model.Support.TicketDepartment.Identifiers;

/// <summary>Strongly-typed primary key of a <c>TicketDepartment</c> row.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct TicketDepartmentId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a raw key value coming from a route, query result, or request payload.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The strongly-typed identifier.</returns>
    public static TicketDepartmentId From(long value) => new(value);
}

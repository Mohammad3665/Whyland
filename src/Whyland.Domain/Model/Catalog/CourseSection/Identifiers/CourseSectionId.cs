namespace Whyland.Domain.Model.Catalog.CourseSection.Identifiers;

/// <summary>Key of a section that groups the episodes of a course.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct CourseSectionId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static CourseSectionId From(long value) => new(value);
}

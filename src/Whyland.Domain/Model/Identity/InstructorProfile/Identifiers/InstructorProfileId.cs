namespace Whyland.Domain.Model.Identity.InstructorProfile.Identifiers;

/// <summary>Key of the teaching profile of an instructor account.</summary>
/// <param name="Value">The GUID the row was created with.</param>
public readonly record struct InstructorProfileId(Guid Value) : IStronglyTypedId<Guid>
{
    /// <summary>Wraps a key that arrives as a raw guid — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static InstructorProfileId From(Guid value) => new(value);
}

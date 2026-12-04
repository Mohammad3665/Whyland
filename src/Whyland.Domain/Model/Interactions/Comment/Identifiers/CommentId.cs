namespace Whyland.Domain.Model.Interactions.Comment.Identifiers;

/// <summary>Key of a comment row. A comment belongs either to a course or to a blog post, so one identity type serves both and neither aggregate can be handed the other's key by accident.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct CommentId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static CommentId From(long value) => new(value);
}

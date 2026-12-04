namespace Whyland.Domain.Model.Catalog.EpisodeAttachment.Identifiers;

/// <summary>Key of a file offered next to an episode.</summary>
/// <param name="Value">The identity number PostgreSQL generates for the row.</param>
public readonly record struct EpisodeAttachmentId(long Value) : IStronglyTypedId<long>
{
    /// <summary>Wraps a key that arrives as a raw long — a route value, a database read or a request field.</summary>
    /// <param name="value">The raw key value.</param>
    /// <returns>The identifier wrapping the raw key.</returns>
    public static EpisodeAttachmentId From(long value) => new(value);
}

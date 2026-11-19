namespace Whyland.Shared.Dtos.Catalog.Episode;

/// <summary>
/// One row of the episode trash: the live listing columns plus the deletion stamp. The parameter
/// order mirrors the SQL select order; Dapper binds a positional record in that order.
/// </summary>
public sealed record EpisodeTrashItemDto(
    long Id,
    long SectionId,
    string Title,
    string Description,
    int DisplayOrder,
    bool IsFree,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    int DurationSeconds,
    bool HasVideo,
    int AttachmentCount,
    string? VideoUrl,
    string? DeletedByName);

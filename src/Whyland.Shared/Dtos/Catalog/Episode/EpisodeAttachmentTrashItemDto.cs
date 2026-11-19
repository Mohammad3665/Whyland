namespace Whyland.Shared.Dtos.Catalog.Episode;

/// <summary>
/// One row of the episode attachment trash: the live listing columns plus the deletion stamp.
/// </summary>
public sealed record EpisodeAttachmentTrashItemDto(
    long Id,
    long EpisodeId,
    string FileName,
    string ContentType,
    long Size,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? DeletedByName);

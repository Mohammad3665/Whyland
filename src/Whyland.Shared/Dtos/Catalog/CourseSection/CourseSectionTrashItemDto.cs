namespace Whyland.Shared.Dtos.Catalog.CourseSection;

/// <summary>
/// One row of the course section trash: the live listing columns plus the deletion stamp. The
/// parameter order mirrors the SQL select order; Dapper binds a positional record in that order.
/// </summary>
public sealed record CourseSectionTrashItemDto(
    long Id,
    long CourseId,
    string Title,
    int DisplayOrder,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    int EpisodeCount,
    string? DeletedByName);

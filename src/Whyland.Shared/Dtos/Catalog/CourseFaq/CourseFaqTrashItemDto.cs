namespace Whyland.Shared.Dtos.Catalog.CourseFaq;

/// <summary>
/// One row of the course question trash: the live listing columns plus the deletion stamp.
/// </summary>
public sealed record CourseFaqTrashItemDto(
    long Id,
    long CourseId,
    string Title,
    string Description,
    int DisplayOrder,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? DeletedByName);

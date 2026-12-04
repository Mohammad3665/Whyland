namespace Whyland.Shared.Dtos.Catalog.Course;

/// <summary>One row of the course trash: the live listing columns plus the deletion stamp.</summary>
public sealed record CourseTrashItemDto(
    long Id,
    string Name,
    string LatinName,
    string Slug,
    decimal? Price,
    int DiscountType,
    decimal? DiscountValue,
    bool IsSaleActive,
    int DisplayStatus,
    bool IsFeatured,
    bool IsAmazing,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? MainImageUrl,
    string? CategoryNames,
    string? InstructorNames,
    string? DeletedByName);

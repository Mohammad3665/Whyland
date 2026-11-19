namespace Whyland.Shared.Dtos.Catalog.Course;

/// <summary>
/// One row of the course trash: the live listing columns plus the deletion stamp. The enum columns
/// stay numeric, exactly as the live read model stores them, so the page maps them to its badges.
/// The parameter order mirrors the SQL select order; Dapper binds a positional record in that order.
/// </summary>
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

namespace Whyland.Shared.Dtos.Content.Faq;

/// <summary>
/// One row of the FAQ trash: the live listing columns plus the deletion stamp.
/// </summary>
public sealed record FaqTrashItemDto(
    long Id,
    string Title,
    string Description,
    int DisplayOrder,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? DeletedAt,
    string? DeletedByName);

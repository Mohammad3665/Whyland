namespace Whyland.Shared.Dtos.Catalog.Category;

/// <summary>
/// One row of the category trash («سطل اشغال»): a soft-deleted category with the two columns the
/// normal listing no longer carries — when it was deleted and by whom.
/// <para>
/// The row is everything the trash table and its details modal show, so opening the modal costs no
/// extra request, exactly like the live listing.
/// </para>
/// <param name="Id">The unique identifier of the category.</param>
/// <param name="Name">The Persian name shown in the catalogue.</param>
/// <param name="LatinName">The Latin equivalent, used for slugs.</param>
/// <param name="DisplayOrder">Ordering weight inside its sibling group.</param>
/// <param name="ParentId">The parent category, or null for a root.</param>
/// <param name="ParentName">The parent's name, or null when the row is a root.</param>
/// <param name="IsActive">Whether the category was visible on the site when it was deleted.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="CreatedBy">Identifier of the user who created the row.</param>
/// <param name="CreatedByName">Full name of that account, or null when the row has no author.</param>
/// <param name="UpdatedAt">UTC timestamp of the last modification; null until the first update.</param>
/// <param name="UpdatedBy">Identifier of the user who last changed the row.</param>
/// <param name="UpdatedByName">The full name of the account behind <paramref name="UpdatedBy"/>.</param>
/// <param name="DeletedAt">UTC timestamp of the soft delete.</param>
/// <param name="DeletedByName">Full name of the account that soft-deleted the row, when it resolved.</param>
public sealed record CategoryTrashItemDto(
    long Id,
    string Name,
    string LatinName,
    int DisplayOrder,
    long? ParentId,
    string? ParentName,
    bool IsActive,
    DateTime CreatedAt,
    Guid? CreatedBy,
    string? CreatedByName,
    DateTime? UpdatedAt,
    Guid? UpdatedBy,
    string? UpdatedByName,
    DateTime? DeletedAt,
    string? DeletedByName);

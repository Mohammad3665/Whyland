namespace Whyland.Shared.Dtos.Catalog.Category;

/// <summary>
/// One row of the admin category table, and at the same time everything the details modal shows:
/// the category's own fields plus the audit columns, so opening the modal is a lookup in the rows
/// the table already holds and never a second round-trip.
/// <para>
/// The soft-delete columns are deliberately absent: a deleted row never reaches this list, and a
/// live one has nothing to show there. They live on <see cref="CategoryTrashItemDto"/> instead.
/// </para>
/// <param name="Id">The unique identifier of the category.</param>
/// <param name="Name">The Persian name shown in the catalogue.</param>
/// <param name="LatinName">The Latin equivalent, used for slugs.</param>
/// <param name="DisplayOrder">Ordering weight; counts inside the sibling group, not globally.</param>
/// <param name="ParentId">The parent category, or null for a root.</param>
/// <param name="ParentName">The parent's name, or null when the row is a root.</param>
/// <param name="Depth">The level the category sits on; a root is 1 and the ceiling is 3.</param>
/// <param name="IsActive">Whether the category is visible on the site.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="CreatedBy">Identifier of the user who created the row.</param>
/// <param name="CreatedByName">Full name of that account, or null when the row has no author.</param>
/// <param name="UpdatedAt">UTC timestamp of the last modification; null until the first update.</param>
/// <param name="UpdatedBy">Identifier of the user who last changed the row.</param>
/// <param name="UpdatedByName">The full name of the account behind <paramref name="UpdatedBy"/>.</param>
public sealed record CategoryListItemDto(
    long Id,
    string Name,
    string LatinName,
    int DisplayOrder,
    long? ParentId,
    string? ParentName,
    int Depth,
    bool IsActive,
    DateTime CreatedAt,
    Guid? CreatedBy,
    string? CreatedByName,
    DateTime? UpdatedAt,
    Guid? UpdatedBy,
    string? UpdatedByName);

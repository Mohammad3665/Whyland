namespace Whyland.Shared.Dtos.Blog.BlogPost;

/// <summary>
/// One row of the blog post trash («سطل اشغال»): a soft-deleted post with the deletion stamp the
/// normal listing no longer carries.
/// <para>
/// It carries the same fields as the live row, so the trash table, its details modal and the
/// restore confirmation all read one object and need no second request.
/// </para>
/// <param name="Id">The unique identifier of the post.</param>
/// <param name="Title">The post title.</param>
/// <param name="ShortDescription">The excerpt shown in listings.</param>
/// <param name="Content">The full article body.</param>
/// <param name="AuthorId">The authoring account identifier.</param>
/// <param name="AuthorName">Full name of the author, resolved by joining the account.</param>
/// <param name="CategoryId">The blog category identifier.</param>
/// <param name="CategoryName">Name of the category the post is filed under.</param>
/// <param name="Image">The stored relative image path, or null when no cover was uploaded.</param>
/// <param name="ImageUrl">Public URL of the stored cover image, or null.</param>
/// <param name="ThumbnailUrl">Public URL of its thumbnail, or null.</param>
/// <param name="DisplayOrder">Ordering weight inside the category.</param>
/// <param name="DisplayStatus">Visibility status as a string (Draft, Published, Hidden).</param>
/// <param name="Slug">The unique URL segment of the post.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="CreatedBy">Identifier of the creating account.</param>
/// <param name="CreatedByName">Full name of the creating account, when it resolved.</param>
/// <param name="UpdatedAt">UTC timestamp of the last change; null until the first update.</param>
/// <param name="UpdatedBy">Identifier of the last editing account.</param>
/// <param name="UpdatedByName">Full name of the last editing account, when it resolved.</param>
/// <param name="DeletedAt">UTC timestamp of the soft delete.</param>
/// <param name="DeletedByName">Full name of the account that soft-deleted the row, when it resolved.</param>
public sealed record BlogPostTrashItemDto(
    long Id,
    string Title,
    string ShortDescription,
    string Content,
    Guid AuthorId,
    string? AuthorName,
    long CategoryId,
    string? CategoryName,
    string? Image,
    string? ImageUrl,
    string? ThumbnailUrl,
    int DisplayOrder,
    string DisplayStatus,
    string Slug,
    DateTime CreatedAt,
    Guid? CreatedBy,
    string? CreatedByName,
    DateTime? UpdatedAt,
    Guid? UpdatedBy,
    string? UpdatedByName,
    DateTime? DeletedAt,
    string? DeletedByName);

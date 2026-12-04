using BlogCategoryEntity = Whyland.Domain.Model.Blog.BlogCategory.Entities.BlogCategory;

namespace Whyland.Domain.Model.Blog.BlogCategory.Repositories;

/// <summary>Command-side repository for the BlogCategory aggregate. Implemented with EF Core (change tracking); persistence goes through <c>IUnitOfWork.SaveAsync()</c> — this interface never saves on its own.</summary>
public interface IBlogCategoryCommandRepository
{
    #region Reads

    /// <summary>Returns the tracked blog category, or null when there is none with that identifier.</summary>
    /// <param name="id">Blog category identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<BlogCategoryEntity?> GetByIdAsync(BlogCategoryId id, CancellationToken ct = default);

    /// <summary>Returns the tracked blog category only when it sits in the trash. The live read deliberately hides deleted rows, so the trash actions need this one.</summary>
    /// <param name="id">Blog category identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<BlogCategoryEntity?> GetDeletedByIdAsync(BlogCategoryId id, CancellationToken ct = default);

    /// <summary>Returns every live blog category, tracked.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Every category that is not soft-deleted.</returns>
    Task<IReadOnlyList<BlogCategoryEntity>> GetLiveAllAsync(CancellationToken ct = default);

    /// <summary>Whether another live blog category already uses this slug. The slug is the segment the public blog URL is built from, so it is unique across the whole taxonomy rather than per sibling group.</summary>
    /// <param name="slug">The slug to look for, already trimmed and lower-cased.</param>
    /// <param name="excludeId">A row that must not count against itself, when editing.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when another live blog category already uses the slug.</returns>
    Task<bool> IsSlugTakenAsync(
        string slug,
        BlogCategoryId? excludeId = null,
        CancellationToken ct = default);

    /// <summary>Counts the live posts filed under the category; a non-zero count blocks deletion.</summary>
    /// <param name="id">The category whose posts are counted.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The computed count.</returns>
    Task<int> CountLivePostsAsync(BlogCategoryId id, CancellationToken ct = default);

    #endregion

    #region Writes

    /// <summary>Stages a new blog category; persisted on SaveAsync.</summary>
    /// <param name="category">The category to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(BlogCategoryEntity category, CancellationToken ct = default);

    /// <summary>Stages an existing blog category for update; persisted on SaveAsync.</summary>
    /// <param name="category">The tracked category to update.</param>
    void Update(BlogCategoryEntity category);

    /// <summary>Marks the blog category as soft-deleted, keeping the row for its audit trail.</summary>
    /// <param name="category">The tracked category to soft-delete.</param>
    void SoftDelete(BlogCategoryEntity category);

    /// <summary>Clears the deletion stamp so the category returns to the live listing.</summary>
    /// <param name="category">The tracked, deleted category to bring back.</param>
    void Restore(BlogCategoryEntity category);

    /// <summary>Stages the row for a permanent delete. The change is persisted on SaveAsync; a row that still has a referencing post or child makes the database refuse it, which the caller reports.</summary>
    /// <param name="category">The tracked, deleted category to remove for good.</param>
    void Purge(BlogCategoryEntity category);

    /// <summary>Switches off every live descendant of <paramref name="id"/>; the change is staged until the next save.</summary>
    /// <param name="id">The identifier of the category whose subtree is being switched off.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>How many descendants were switched off.</returns>
    Task<int> DeactivateDescendantsAsync(BlogCategoryId id, CancellationToken ct = default);

    #endregion

    #region Ordering

    /// <summary>Stages the visual order a drag &amp; drop produced.</summary>
    /// <param name="orderedIds">The category identifiers in the new visual order.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ReorderAsync(IReadOnlyList<BlogCategoryId> orderedIds, CancellationToken ct = default);

    /// <summary>Stages a compaction of DisplayOrder to an unbroken 1..n sequence inside every sibling group (the root level counts as a group of its own), so a gap left by a delete closes and the numbers the client never sent stay in step.</summary>
    /// <param name="ct">Cancellation token.</param>
    Task RenumberAsync(CancellationToken ct = default);

    #endregion
}

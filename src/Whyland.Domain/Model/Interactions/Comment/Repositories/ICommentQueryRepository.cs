using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Shared.Dtos.Interactions.Comment;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Interactions.Comment.Repositories;

/// <summary>Query-side repository for the Comment aggregate. Implemented with Dapper for lightweight, non-tracked read queries.</summary>
public interface ICommentQueryRepository
{
    /// <summary>Returns every live comment of one course with its author and, for a reply, the name of the author it answers. Ordering and the nesting depth are decided by the caller.</summary>
    /// <param name="courseId">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The visible comments on the course, with their replies.</returns>
    Task<IReadOnlyList<PublicCommentDto>> GetForCourseAsync(long courseId, CancellationToken ct = default);

    /// <summary>Returns every live comment of one blog post with its author and, for a reply, the name of the author it answers. Ordering and the nesting depth are decided by the caller.</summary>
    /// <param name="blogPostId">Blog post identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The visible comments on the post, with their replies.</returns>
    Task<IReadOnlyList<PublicCommentDto>> GetForBlogPostAsync(long blogPostId, CancellationToken ct = default);

    /// <summary>Returns one page of rows for the admin comment table scoped to a course or blog post.</summary>
    /// <param name="filter">Pagination, ordering and search criteria.</param>
    /// <param name="conditions">Conditions built by the generic filter picker.</param>
    /// <param name="courseId">Optional course filter confining results to one course.</param>
    /// <param name="blogPostId">Optional blog post filter confining results to one article.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One page of comments for the admin table scoped to a course or post.</returns>
    Task<DataTableResult<CommentListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        long? courseId = null,
        long? blogPostId = null,
        CancellationToken ct = default);

    /// <summary>Returns one page of rows for the admin comment trash table scoped to a course or blog post.</summary>
    /// <param name="filter">Pagination, ordering and search criteria.</param>
    /// <param name="conditions">Conditions built by the generic filter picker.</param>
    /// <param name="courseId">Optional course filter confining results to one course.</param>
    /// <param name="blogPostId">Optional blog post filter confining results to one article.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One page of trashed comments scoped to a course or post.</returns>
    Task<DataTableResult<CommentTrashItemDto>> GetDeletedForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        long? courseId = null,
        long? blogPostId = null,
        CancellationToken ct = default);

    /// <summary>Returns one comment in full with its target and author, or null.</summary>
    /// <param name="id">Comment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CommentDto?> GetByIdAsync(CommentId id, CancellationToken ct = default);

    /// <summary>Whether a published course with the given id exists, so a comment may be posted on it.</summary>
    /// <param name="courseId">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a published course with that id exists.</returns>
    Task<bool> CourseExistsAsync(long courseId, CancellationToken ct = default);

    /// <summary>Whether a published blog post with the given id exists, so a comment may be posted on it.</summary>
    /// <param name="blogPostId">Blog post identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when a published post with that id exists.</returns>
    Task<bool> BlogPostExistsAsync(long blogPostId, CancellationToken ct = default);
}

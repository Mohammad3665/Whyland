using Whyland.Domain.Model.Blog.BlogPost.Entities;
using Whyland.Domain.Model.Catalog.Course.Entities;
using Whyland.Domain.Model.Identity.User.Entities;
using Whyland.Domain.Model.Interactions.Comment.Errors;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Shared.Results;

namespace Whyland.Domain.Model.Interactions.Comment.Entities;

/// <summary>One comment written by an account, attached either to a course or to a blog post (never both), and optionally written as a reply to another comment on the same target.</summary>
public class Comment : BaseEntity<CommentId>, ISoftDeletable
{
    #region Limits

    /// <summary>Maximum allowed length of <see cref="Body"/>; also the database column size.</summary>
    public const int MaxBodyLength = 1000;

    #endregion

    #region Properties

    /// <summary>The comment text. Plain text, never HTML.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>The course this comment belongs to, or null when it belongs to a blog post.</summary>
    public CourseId? CourseId { get; private set; }

    /// <summary>The blog post this comment belongs to, or null when it belongs to a course.</summary>
    public BlogPostId? BlogPostId { get; private set; }

    /// <summary>The comment this one answers, or null for a root comment.</summary>
    public CommentId? ParentId { get; private set; }

    /// <summary>The account that wrote the comment.</summary>
    public UserId AuthorId { get; private set; }

    /// <summary>The identifier of the user who performed the soft-delete operation.</summary>
    public UserId? DeletedBy { get; private set; }

    /// <summary>Whether the row has been soft-deleted and must be excluded from ordinary queries.</summary>
    public bool IsDeleted { get; private set; }

    /// <summary>The UTC time at which the row was soft-deleted.</summary>
    public DateTime? DeletedAt { get; private set; }

    #endregion

    #region Relations

    /// <summary>The course this comment belongs to, when it is a course comment.</summary>
    public Course? Course { get; private set; }

    /// <summary>The blog post this comment belongs to, when it is a blog comment.</summary>
    public BlogPost? BlogPost { get; private set; }

    /// <summary>The comment this one answers, when it is a reply.</summary>
    public Comment? Parent { get; private set; }

    /// <summary>The account that wrote the comment.</summary>
    public User Author { get; private set; } = null!;

    #endregion

    #region Construction

    /// <summary>Parameterless constructor required by ORMs (e.g. EF Core). Not intended for direct use — create instances via <see cref="Create"/>.</summary>
    /// <returns>The resulting value.</returns>
    private Comment() { }

    /// <summary>Creates a comment on one target after validating the body and the target.</summary>
    /// <param name="body">The comment text. Will be trimmed.</param>
    /// <param name="courseId">The course the comment belongs to, or null.</param>
    /// <param name="blogPostId">The blog post the comment belongs to, or null.</param>
    /// <param name="authorId">The account writing the comment.</param>
    /// <param name="parentId">The comment being answered, or null for a root comment.</param>
    /// <returns>A successful result with the new comment, or the first violated invariant.</returns>
    public static Result<Comment> Create(
        string body,
        CourseId? courseId,
        BlogPostId? blogPostId,
        UserId authorId,
        CommentId? parentId = null)
    {
        var comment = new Comment();
        var applied = comment.Apply(body, courseId, blogPostId, authorId, parentId);
        return applied.IsFailure ? applied.Error : comment;
    }

    /// <summary>Marks the comment as deleted so the global query filter hides it. The first deletion time wins; re-deleting an already hidden row leaves its original stamp intact.</summary>
    public void MarkDeleted()
    {
        IsDeleted = true;
        DeletedAt ??= DateTime.UtcNow;
    }

    /// <summary>Brings a soft-deleted comment back into the live list by clearing every deletion stamp.</summary>
    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
        DeletedBy = null;
    }

    /// <summary>Trims, validates and assigns every value. On failure the instance is left unchanged.</summary>
    /// <param name="body">The body.</param>
    /// <param name="courseId">The course id.</param>
    /// <param name="blogPostId">The blog post id.</param>
    /// <param name="authorId">The author id.</param>
    /// <param name="parentId">The parent id.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    private Result Apply(
        string body,
        CourseId? courseId,
        BlogPostId? blogPostId,
        UserId authorId,
        CommentId? parentId)
    {
        var trimmedBody = body?.Trim();

        if (string.IsNullOrWhiteSpace(trimmedBody))
            return CommentErrors.FieldRequired(nameof(Body));

        if (trimmedBody.Length > MaxBodyLength)
            return CommentErrors.FieldTooLong(nameof(Body), MaxBodyLength);

        // A comment hangs on exactly one aggregate: both targets or neither are both meaningless.
        if (courseId is null == blogPostId is null)
            return CommentErrors.InvalidTarget();

        if (authorId == default)
            return CommentErrors.FieldRequired(nameof(AuthorId));

        Body = trimmedBody;
        CourseId = courseId;
        BlogPostId = blogPostId;
        AuthorId = authorId;

        // A reply to itself is impossible (its key does not exist yet), so no cycle can start here.
        ParentId = parentId == default ? null : parentId;

        return Result.Success();
    }

    #endregion
}

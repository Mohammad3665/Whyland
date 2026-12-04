using Whyland.Domain.Common.Errors;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using CommentEntity = Whyland.Domain.Model.Interactions.Comment.Entities.Comment;

namespace Whyland.Domain.Model.Interactions.Comment.Errors;

/// <summary>Every failure the <see cref="CommentEntity"/> aggregate can report, including the ones raised by the handlers that save, moderate or read it.</summary>
public static class CommentErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<CommentEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<CommentEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>A comment must belong to exactly one target: a course or a blog post. Both, or neither, are refused here and by the check constraint on the table.</summary>
    /// <returns>The error for a comment target that is not supported.</returns>
    public static DomainError InvalidTarget() =>
        DomainError.For<CommentEntity>(nameof(InvalidTarget), ErrorType.Validation);

    /// <summary>No comment exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(CommentId id) =>
        DomainError.For<CommentEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>No published course exists with the given identifier, so it takes no comments.</summary>
    /// <param name="courseId">The course identifier that was looked up.</param>
    /// <returns>The error for a course that does not exist.</returns>
    public static DomainError CourseNotFound(long courseId) =>
        DomainError.For<CommentEntity>(nameof(CourseNotFound), ErrorType.NotFound, field: null, ("CourseId", courseId));

    /// <summary>No published blog post exists with the given identifier, so it takes no comments.</summary>
    /// <param name="blogPostId">The blog post identifier that was looked up.</param>
    /// <returns>The error for a post that does not exist.</returns>
    public static DomainError BlogPostNotFound(long blogPostId) =>
        DomainError.For<CommentEntity>(nameof(BlogPostNotFound), ErrorType.NotFound, field: null, ("BlogPostId", blogPostId));

    /// <summary>The comment being answered does not exist on this target.</summary>
    /// <param name="parentId">The parent identifier that was looked up.</param>
    /// <returns>The error for a parent that does not exist.</returns>
    public static DomainError ParentNotFound(CommentId parentId) =>
        DomainError.For<CommentEntity>(nameof(ParentNotFound), ErrorType.NotFound, field: null, ("ParentId", parentId));

    /// <summary>The signed-in account does not own this comment and may not delete it.</summary>
    /// <returns>The error for a caller who does not own the record.</returns>
    public static DomainError NotOwner() =>
        DomainError.For<CommentEntity>(nameof(NotOwner), ErrorType.Forbidden);

    /// <summary>The comment could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<CommentEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The comment could not be deleted (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be soft-deleted.</returns>
    public static DomainError SoftDeleteFailed() =>
        DomainError.For<CommentEntity>(nameof(SoftDeleteFailed), ErrorType.Unexpected);

    /// <summary>The comment could not be restored (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be restored.</returns>
    public static DomainError RestoreFailed() =>
        DomainError.For<CommentEntity>(nameof(RestoreFailed), ErrorType.Unexpected);

    /// <summary>The comment could not be purged (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be purged.</returns>
    public static DomainError PurgeFailed() =>
        DomainError.For<CommentEntity>(nameof(PurgeFailed), ErrorType.Unexpected);

    /// <summary>The comments could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<CommentEntity>(nameof(ListFailed), ErrorType.Unexpected);
}

using Whyland.Application.Features.Profile;
using Whyland.Domain.Model.Blog.BlogPost.Identifiers;
using Whyland.Domain.Model.Catalog.Course.Identifiers;
using Whyland.Domain.Model.Identity.User.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Errors;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Shared.Dtos.Interactions.Comment;
using CommentEntity = Whyland.Domain.Model.Interactions.Comment.Entities.Comment;

namespace Whyland.Application.Features.Public.Interactions.Comments;

/// <summary>Shared thread ordering and comment creation steps used by both course and blog comment features, so both target kinds follow the exact same nesting, reply validation and error contracts.</summary>
internal static class PublicCommentSupport
{
    /// <summary>How deep the indentation goes; deeper replies still appear, one level in.</summary>
    private const int MaxIndentDepth = 4;

    /// <summary>Nests flat comment rows into a pre-ordered thread for rendering on public pages.</summary>
    /// <param name="rows">Live comments returned for one target.</param>
    /// <param name="viewerId">Signed-in viewer identifier, used to compute <c>CanDelete</c>.</param>
    /// <returns>The comments arranged into their reply threads.</returns>
    internal static IReadOnlyList<PublicCommentThreadItemDto> BuildThread(
        IReadOnlyList<PublicCommentDto> rows,
        Guid? viewerId)
    {
        // Newest first at every level, which is what a reader expects when reopening a page.
        // A root comment is filed under 0 because a dictionary has no null key and ids start at 1.
        var byParent = rows
            .GroupBy(x => x.ParentId ?? 0)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToList());

        var thread = new List<PublicCommentThreadItemDto>(rows.Count);

        void Walk(long parentId, int depth)
        {
            if (!byParent.TryGetValue(parentId, out var children))
                return;

            var indent = depth > MaxIndentDepth ? MaxIndentDepth : depth;

            foreach (var comment in children)
            {
                thread.Add(new PublicCommentThreadItemDto(
                    comment.Id,
                    comment.ParentId,
                    indent,
                    comment.Body,
                    comment.AuthorId,
                    comment.AuthorName,
                    ProfileImageStore.ToPublicUrl(comment.AuthorAvatarPath),
                    comment.ReplyToAuthorName,
                    comment.CreatedAt,
                    viewerId is { } id && id == comment.AuthorId));

                Walk(comment.Id, depth + 1);
            }
        }

        Walk(0, 1);

        return thread;
    }

    /// <summary>Validates an optional parent within the same target, creates the comment and saves it.</summary>
    /// <param name="unitOfWork">Provides the comment command repository and SaveAsync.</param>
    /// <param name="body">Raw comment text.</param>
    /// <param name="courseId">Course target when commenting on a course; otherwise null.</param>
    /// <param name="blogPostId">Blog post target when commenting on an article; otherwise null.</param>
    /// <param name="authorId">Signed-in author identifier.</param>
    /// <param name="requestedParentId">Parent comment identifier when replying, or null.</param>
    /// <param name="parentBelongsToTarget">Predicate ensuring the parent belongs to the same target entity.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the long, or the reason the operation failed.</returns>
    internal static async Task<Result<long>> CreateAsync(
        IUnitOfWork unitOfWork,
        string body,
        CourseId? courseId,
        BlogPostId? blogPostId,
        Guid authorId,
        long? requestedParentId,
        Func<CommentEntity, bool> parentBelongsToTarget,
        CancellationToken ct)
    {
        CommentId? parentId = null;

        if (requestedParentId is { } parentKey)
        {
            var parent = await unitOfWork.CommentCommandRepository
                .GetByIdAsync(CommentId.From(parentKey), ct);

            // A reply may only continue the conversation it was opened in: another page's thread,
            // or one already removed, is not a valid parent.
            if (parent is null || !parentBelongsToTarget(parent))
                return CommentErrors.ParentNotFound(CommentId.From(parentKey));

            parentId = parent.Id;
        }

        var created = CommentEntity.Create(
            body,
            courseId,
            blogPostId,
            UserId.From(authorId),
            parentId);

        if (created.IsFailure)
            return created.Error;

        var comment = created.Data!;

        await unitOfWork.CommentCommandRepository.AddAsync(comment, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? CommentErrors.CreateFailed() : comment.Id.Value;
    }
}

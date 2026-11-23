using Whyland.Application.Features.Profile;
using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Public.Interactions.Comments.Queries.GetCourseComments;

/// <summary>
/// Handles <see cref="GetCourseCommentsQuery"/>: reads the flat rows and arranges them as a thread,
/// so the page can print them in order without a second pass of its own.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment read repository.</param>
public sealed class GetCourseCommentsQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCourseCommentsQuery, IReadOnlyList<PublicCommentThreadItemDto>>
{
    /// <summary>How deep the indentation goes; deeper replies still appear, one level in.</summary>
    private const int MaxIndentDepth = 4;

    /// <summary>Reads and nests the comments of one course.</summary>
    /// <param name="query">The course and the viewer.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The ordered thread, or a read failure.</returns>
    public async Task<Result<IReadOnlyList<PublicCommentThreadItemDto>>> Handle(
        GetCourseCommentsQuery query,
        CancellationToken ct)
    {
        var rows = await unitOfWork.CommentQueryRepository.GetForCourseAsync(query.CourseId, ct);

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
                    query.ViewerId is { } viewerId && viewerId == comment.AuthorId));

                Walk(comment.Id, depth + 1);
            }
        }

        Walk(0, 1);

        return thread;
    }
}

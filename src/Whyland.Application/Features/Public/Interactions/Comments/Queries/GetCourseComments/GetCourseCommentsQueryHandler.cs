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
    /// <summary>Reads and nests the comments of one course.</summary>
    /// <param name="query">The course and the viewer.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The ordered thread, or a read failure.</returns>
    public async Task<Result<IReadOnlyList<PublicCommentThreadItemDto>>> Handle(
        GetCourseCommentsQuery query,
        CancellationToken ct)
    {
        var rows = await unitOfWork.CommentQueryRepository.GetForCourseAsync(query.CourseId, ct);

        return Result<IReadOnlyList<PublicCommentThreadItemDto>>.Success(PublicCommentSupport.BuildThread(rows, query.ViewerId));
    }
}

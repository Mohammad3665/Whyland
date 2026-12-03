using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Public.Interactions.Comments.Queries.GetBlogComments;

/// <summary>
/// Handles <see cref="GetBlogCommentsQuery"/>: reads the flat rows and arranges them as a thread,
/// so the article page can print them in order without a second pass of its own.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment read repository.</param>
public sealed class GetBlogCommentsQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetBlogCommentsQuery, IReadOnlyList<PublicCommentThreadItemDto>>
{
    /// <summary>Reads and nests the comments of one blog post.</summary>
    /// <param name="query">The blog post and the viewer.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The ordered thread, or a read failure.</returns>
    public async Task<Result<IReadOnlyList<PublicCommentThreadItemDto>>> Handle(
        GetBlogCommentsQuery query,
        CancellationToken ct)
    {
        var rows = await unitOfWork.CommentQueryRepository.GetForBlogPostAsync(query.BlogPostId, ct);

        return Result<IReadOnlyList<PublicCommentThreadItemDto>>.Success(PublicCommentSupport.BuildThread(rows, query.ViewerId));
    }
}

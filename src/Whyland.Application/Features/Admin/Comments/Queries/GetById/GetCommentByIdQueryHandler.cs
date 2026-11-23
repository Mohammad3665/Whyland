using Whyland.Domain.Model.Interactions.Comment.Errors;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetById;

/// <summary>
/// Handles <see cref="GetCommentByIdQuery"/> through the Dapper read repository.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment read repository.</param>
public sealed class GetCommentByIdQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCommentByIdQuery, CommentDto>
{
    /// <summary>Reads one comment.</summary>
    /// <param name="query">The comment identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The comment, or a not-found failure.</returns>
    public async Task<Result<CommentDto>> Handle(GetCommentByIdQuery query, CancellationToken ct)
    {
        var comment = await unitOfWork.CommentQueryRepository.GetByIdAsync(CommentId.From(query.Id), ct);

        return comment is null
            ? CommentErrors.NotFound(CommentId.From(query.Id))
            : comment;
    }
}

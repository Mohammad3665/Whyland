using Whyland.Domain.Model.Blog.BlogPost.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Errors;

namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.CreateBlogComment;

/// <summary>
/// Handles <see cref="CreateBlogCommentCommand"/>: the post must be published, a reply must
/// answer a comment of the same article, and the comment itself is built by the domain.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment repositories.</param>
public sealed class CreateBlogCommentCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<CreateBlogCommentCommand, long>
{
    /// <summary>Creates the comment.</summary>
    /// <param name="command">The target, the author and the text.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The new comment identifier, or the reason it was refused.</returns>
    public async Task<Result<long>> Handle(CreateBlogCommentCommand command, CancellationToken ct)
    {
        if (!await unitOfWork.CommentQueryRepository.BlogPostExistsAsync(command.BlogPostId, ct))
            return CommentErrors.BlogPostNotFound(command.BlogPostId);

        return await PublicCommentSupport.CreateAsync(
            unitOfWork,
            command.Body,
            courseId: null,
            BlogPostId.From(command.BlogPostId),
            command.AuthorId,
            command.ParentId,
            parent => parent.BlogPostId?.Value == command.BlogPostId,
            ct);
    }
}

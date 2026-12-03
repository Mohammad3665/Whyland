using Whyland.Domain.Model.Identity.User.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Errors;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;

namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.DeleteOwnComment;

/// <summary>
/// Handles <see cref="DeleteOwnCommentCommand"/>: only the account that wrote a comment may remove
/// it, and removal is a soft delete so the thread under it survives.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment repositories.</param>
public sealed class DeleteOwnCommentCommandHandler(IUnitOfWork unitOfWork) : ICommandHandler<DeleteOwnCommentCommand>
{
    /// <summary>Deletes the comment for its author.</summary>
    /// <param name="command">The comment and the account asking for its removal.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>Success, or the reason the deletion was refused.</returns>
    public async Task<Result> Handle(DeleteOwnCommentCommand command, CancellationToken ct)
    {
        var comment = await unitOfWork.CommentCommandRepository
            .GetByIdAsync(CommentId.From(command.CommentId), ct);

        if (comment is null)
            return CommentErrors.NotFound(CommentId.From(command.CommentId));

        if (comment.AuthorId != new UserId(command.AuthorId))
            return CommentErrors.NotOwner();

        await unitOfWork.CommentCommandRepository.SoftDeleteSubtreeAsync(comment, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? CommentErrors.SoftDeleteFailed() : Result.Success();
    }
}

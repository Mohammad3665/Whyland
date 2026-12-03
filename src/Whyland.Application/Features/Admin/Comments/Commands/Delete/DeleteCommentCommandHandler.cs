using Whyland.Domain.Model.Interactions.Comment.Errors;

namespace Whyland.Application.Features.Admin.Comments.Commands.Delete;

/// <summary>
/// Handles <see cref="DeleteCommentCommand"/> by soft-deleting the row, so the moderation action
/// keeps the audit trail and the thread under it stays readable.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment repositories.</param>
public sealed class DeleteCommentCommandHandler(IUnitOfWork unitOfWork) : ICommandHandler<DeleteCommentCommand>
{
    /// <summary>Deletes the comment.</summary>
    /// <param name="command">The comment identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>Success, or the reason the deletion was refused.</returns>
    public async Task<Result> Handle(DeleteCommentCommand command, CancellationToken ct)
    {
        var comment = await unitOfWork.CommentCommandRepository
            .GetByIdAsync(command.Id, ct);

        if (comment is null)
            return CommentErrors.NotFound(command.Id);

        await unitOfWork.CommentCommandRepository.SoftDeleteSubtreeAsync(comment, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? CommentErrors.SoftDeleteFailed() : Result.Success();
    }
}

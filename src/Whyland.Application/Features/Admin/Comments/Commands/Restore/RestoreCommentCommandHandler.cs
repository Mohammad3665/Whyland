using Microsoft.EntityFrameworkCore;
using Whyland.Domain.Model.Interactions.Comment.Errors;

namespace Whyland.Application.Features.Admin.Comments.Commands.Restore;

/// <summary>Handles <see cref="RestoreCommentCommand"/> by clearing the deletion stamp through the command repository.</summary>
/// <param name="unitOfWork">Provides access to comment persistence.</param>
public sealed class RestoreCommentCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreCommentCommand>
{
    /// <summary>Handles <see cref="RestoreCommentCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RestoreCommentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CommentCommandRepository;

        var comment = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (comment is null)
            return CommentErrors.NotFound(command.Id);

        try
        {
            repository.Restore(comment);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CommentErrors.RestoreFailed();
        }
    }
}

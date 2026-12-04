using Microsoft.EntityFrameworkCore;
using Whyland.Domain.Model.Interactions.Comment.Errors;

namespace Whyland.Application.Features.Admin.Comments.Commands.Purge;

/// <summary>Handles <see cref="PurgeCommentCommand"/> by removing the trashed comment row for good.</summary>
/// <param name="unitOfWork">Provides access to comment persistence.</param>
public sealed class PurgeCommentCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<PurgeCommentCommand>
{
    /// <summary>Handles <see cref="PurgeCommentCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(PurgeCommentCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CommentCommandRepository;

        var comment = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (comment is null)
            return CommentErrors.NotFound(command.Id);

        await repository.PurgeSubtreeAsync(comment, ct);

        try
        {
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            return CommentErrors.PurgeFailed();
        }
    }
}

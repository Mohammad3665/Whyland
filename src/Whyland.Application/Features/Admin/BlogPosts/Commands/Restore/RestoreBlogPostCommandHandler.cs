using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.BlogPosts.Commands.Restore;

/// <summary>
/// Handles <see cref="RestoreBlogPostCommand"/> by clearing the deletion stamp through the command
/// repository and persisting the change via the unit of work. The listing order is renumbered
/// afterwards, because the post returns with its old display order.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to blog post persistence.</param>
public sealed class RestoreBlogPostCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreBlogPostCommand>
{
    /// <summary>
    /// Restores the requested post, or returns an error when it is not in the trash or persistence
    /// fails.
    /// </summary>
    /// <param name="command">The command carrying the post identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(RestoreBlogPostCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.BlogPostCommandRepository;

        var post = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (post is null)
            return BlogPostErrors.NotFound(command.Id);

        // The slug is unique across the blog. A post created while this one sat in the trash may hold
        // it now, and the unique index only covers live rows, so the collision is reported here by
        // name instead of surfacing as a raw database violation.
        if (await repository.IsSlugTakenAsync(post.Slug, excludeId: command.Id, ct: ct))
            return BlogPostErrors.RestoreSlugTaken(post.Slug);

        try
        {
            repository.Restore(post);

            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(ct);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            // A live row already holds the slug this row brings back.
            return BlogPostErrors.RestoreFailed();
        }
    }
}

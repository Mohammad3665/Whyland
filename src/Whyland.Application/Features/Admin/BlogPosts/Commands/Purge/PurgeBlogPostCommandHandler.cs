using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Application.Features.Admin.EditorImages;

namespace Whyland.Application.Features.Admin.BlogPosts.Commands.Purge;

/// <summary>
/// Handles <see cref="PurgeBlogPostCommand"/> by removing the trashed row for good and then deleting
/// the cover image it owns. The file is only touched once the row is gone: a failed delete must not
/// leave a live row pointing at a missing image.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to blog post persistence.</param>
/// <param name="imageStorageService">The storage service the cover image lives in.</param>
public sealed class PurgeBlogPostCommandHandler(
    IUnitOfWork unitOfWork,
    IImageStorageService imageStorageService) : ICommandHandler<PurgeBlogPostCommand>
{
    /// <summary>
    /// Hard-deletes the requested post and its image, or returns an error when the post is not in the
    /// trash or persistence fails. A post that another row still references makes the database refuse
    /// the delete, which is reported as <see cref="BlogPostErrors.PurgeFailed"/>.
    /// </summary>
    /// <param name="command">The command carrying the post identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(PurgeBlogPostCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.BlogPostCommandRepository;

        var post = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (post is null)
            return BlogPostErrors.NotFound(command.Id);

        // Remembered before the remove: once the row is gone, the path to its file is gone with it.
        var image = post.Image;
        var content = post.Content;

        repository.Purge(post);

        try
        {
            await unitOfWork.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The row could not be removed, so its image must stay where it is.
            return BlogPostErrors.PurgeFailed();
        }

        await BlogPostImageStore.DeleteAsync(imageStorageService, image, ct);

        // The body went with the row, so the pictures it embedded are unreachable too.
        await RichTextImageStore.DeleteAllAsync(imageStorageService, content, ct);

        return Result.Success();
    }
}

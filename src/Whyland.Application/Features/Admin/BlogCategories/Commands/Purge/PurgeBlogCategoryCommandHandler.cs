using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.BlogCategories.Commands.Purge;

/// <summary>
/// Handles <see cref="PurgeBlogCategoryCommand"/> by removing the trashed row for good. A category
/// that still has a referencing post or child makes the database refuse the delete, which is
/// reported as <see cref="BlogCategoryErrors.PurgeFailed"/> instead of an exception.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to blog category persistence.</param>
public sealed class PurgeBlogCategoryCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<PurgeBlogCategoryCommand>
{
    /// <summary>
    /// Hard-deletes the requested category, or returns an error when it is not in the trash, still
    /// referenced, or persistence fails.
    /// </summary>
    /// <param name="command">The command carrying the category identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(PurgeBlogCategoryCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.BlogCategoryCommandRepository;

        var category = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (category is null)
            return BlogCategoryErrors.NotFound(command.Id);

        repository.Purge(category);

        try
        {
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            // The database refused the delete because a post or a child still points at the row.
            return BlogCategoryErrors.PurgeFailed();
        }
    }
}

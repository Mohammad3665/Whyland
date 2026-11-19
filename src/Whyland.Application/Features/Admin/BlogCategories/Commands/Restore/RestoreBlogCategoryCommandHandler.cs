using Microsoft.EntityFrameworkCore;

namespace Whyland.Application.Features.Admin.BlogCategories.Commands.Restore;

/// <summary>
/// Handles <see cref="RestoreBlogCategoryCommand"/> by clearing the deletion stamp through the
/// command repository and persisting the change via the unit of work. The sibling group is
/// renumbered afterwards, because the row returns to the tree with its old display order.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to blog category persistence.</param>
public sealed class RestoreBlogCategoryCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<RestoreBlogCategoryCommand>
{
    /// <summary>
    /// Restores the requested category, or returns an error when it is not in the trash or
    /// persistence fails.
    /// </summary>
    /// <param name="command">The command carrying the category identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(RestoreBlogCategoryCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.BlogCategoryCommandRepository;

        var category = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (category is null)
            return BlogCategoryErrors.NotFound(command.Id);

        // The slug is unique across the whole taxonomy. A category created while this one sat in the
        // trash may hold it now, and the unique index only covers live rows, so the collision is
        // reported here by name instead of surfacing as a raw database violation.
        if (await repository.IsSlugTakenAsync(category.Slug, excludeId: command.Id, ct: ct))
            return BlogCategoryErrors.RestoreSlugTaken(category.Slug);

        try
        {
            repository.Restore(category);

            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(ct);
            await unitOfWork.SaveAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            // A live row already holds the slug this row brings back.
            return BlogCategoryErrors.RestoreFailed();
        }
    }
}

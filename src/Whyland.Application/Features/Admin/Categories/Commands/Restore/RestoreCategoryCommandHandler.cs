using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Caching;

namespace Whyland.Application.Features.Admin.Categories.Commands.Restore;

/// <summary>
/// Handles <see cref="RestoreCategoryCommand"/> by clearing the deletion stamp through the command
/// repository and persisting the change via the unit of work. The sibling group is renumbered
/// afterwards, because the row returns to the tree with its old display order.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to category persistence.</param>
/// <param name="cache">Invalidates cached category views after commit.</param>
public sealed class RestoreCategoryCommandHandler(
    IUnitOfWork unitOfWork,
    ICacheService cache)
    : ICommandHandler<RestoreCategoryCommand>
{
    /// <summary>
    /// Restores the requested category, or returns an error when it is not in the trash or
    /// persistence fails.
    /// </summary>
    /// <param name="command">The command carrying the category identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(RestoreCategoryCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CategoryCommandRepository;

        var category = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (category is null)
            return CategoryErrors.NotFound(command.Id);

        // The name is unique inside its sibling group. A row created while this one sat in the trash
        // may hold it now, and restoring would put two identically named rows in the same level; the
        // admin is told which name clashes instead of getting a silent duplicate.
        if (await repository.IsNameTakenAsync(category.Name, category.ParentId, command.Id, ct))
            return CategoryErrors.RestoreNameTaken(category.Name);

        try
        {
            repository.Restore(category);

            // First save clears the stamp so the compaction below counts the row as live again.
            await unitOfWork.SaveAsync(ct);

            await repository.RenumberAsync(ct);
            await unitOfWork.SaveAsync(ct);
            await cache.InvalidateAsync<Category>(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            // A live row already holds the name or slug this row brings back.
            return CategoryErrors.RestoreFailed();
        }
    }
}

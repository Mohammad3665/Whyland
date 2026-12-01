using Microsoft.EntityFrameworkCore;
using Whyland.Application.Common.Abstractions.Caching;

namespace Whyland.Application.Features.Admin.Categories.Commands.Purge;

/// <summary>
/// Handles <see cref="PurgeCategoryCommand"/> by removing the trashed row for good. A category still
/// referenced by another row (a course, for instance) makes the database refuse the delete, which is
/// reported as <see cref="CategoryErrors.PurgeFailed"/> instead of an exception.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to category persistence.</param>
/// <param name="cache">Invalidates cached category views after commit.</param>
public sealed class PurgeCategoryCommandHandler(
    IUnitOfWork unitOfWork,
    ICacheService cache)
    : ICommandHandler<PurgeCategoryCommand>
{
    /// <summary>
    /// Hard-deletes the requested category, or returns an error when it is not in the trash, still
    /// referenced, or persistence fails.
    /// </summary>
    /// <param name="command">The command carrying the category identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(PurgeCategoryCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.CategoryCommandRepository;

        var category = await repository.GetDeletedByIdAsync(command.Id, ct);
        if (category is null)
            return CategoryErrors.NotFound(command.Id);

        repository.Purge(category);

        try
        {
            await unitOfWork.SaveAsync(ct);
            await cache.InvalidateAsync<Category>(ct);
            return Result.Success();
        }
        catch (DbUpdateException)
        {
            // The database refused the delete because a foreign key still points at the row.
            return CategoryErrors.PurgeFailed();
        }
    }
}

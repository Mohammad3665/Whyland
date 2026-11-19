using Whyland.Shared.Dtos.Catalog.Category;

namespace Whyland.Application.Features.Admin.Categories.Queries.GetDeletedForDataTable;

/// <summary>
/// Handles <see cref="GetDeletedCategoriesForDataTableQuery"/> by delegating the page lookup to the
/// Dapper-backed query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to category query data.</param>
/// <param name="logger">The logger used to record infrastructure failures behind the mask.</param>
public class GetDeletedCategoriesForDataTableQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedCategoriesForDataTableQueryHandler> logger) :
    IQueryHandler<GetDeletedCategoriesForDataTableQuery, DataTableResult<CategoryTrashItemDto>>
{
    /// <summary>
    /// Runs the trash listing against the database and returns the paged result. Infrastructure
    /// failures are logged and masked behind the same generic error the live listing uses.
    /// </summary>
    /// <param name="query">The query carrying the DataTable filter and the picker conditions.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The paged trash rows, or an error.</returns>
    public async Task<Result<DataTableResult<CategoryTrashItemDto>>> Handle(
        GetDeletedCategoriesForDataTableQuery query, CancellationToken ct)
    {
        try
        {
            var result = await unitOfWork.CategoryQueryRepository.GetDeletedForDataTableAsync(
                query.Filter, query.Filters, ct);
            return Result<DataTableResult<CategoryTrashItemDto>>.Success(result);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex,
                "Trash listing failed for Categories (Draw={Draw}, Start={Start}).",
                query.Filter.Draw, query.Filter.Start);

            return Result<DataTableResult<CategoryTrashItemDto>>.Failure(CategoryErrors.ListFailed());
        }
    }
}

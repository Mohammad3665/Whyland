using Whyland.Shared.Dtos.Blog.BlogCategory;

namespace Whyland.Application.Features.Admin.BlogCategories.Queries.GetDeletedForDataTable;

/// <summary>
/// Handles <see cref="GetDeletedBlogCategoriesForDataTableQuery"/> by delegating the page lookup to
/// the Dapper-backed query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to blog category query data.</param>
/// <param name="logger">The logger used to record infrastructure failures behind the mask.</param>
public class GetDeletedBlogCategoriesForDataTableQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedBlogCategoriesForDataTableQueryHandler> logger) :
    IQueryHandler<GetDeletedBlogCategoriesForDataTableQuery, DataTableResult<BlogCategoryTrashItemDto>>
{
    /// <summary>
    /// Runs the trash listing against the database and returns the paged result.
    /// </summary>
    /// <param name="query">The query carrying the DataTable filter and the picker conditions.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The paged trash rows, or an error.</returns>
    public async Task<Result<DataTableResult<BlogCategoryTrashItemDto>>> Handle(
        GetDeletedBlogCategoriesForDataTableQuery query, CancellationToken ct)
    {
        try
        {
            var result = await unitOfWork.BlogCategoryQueryRepository.GetDeletedForDataTableAsync(
                query.Filter, query.Filters, ct);
            return Result<DataTableResult<BlogCategoryTrashItemDto>>.Success(result);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex,
                "Trash listing failed for BlogCategories (Draw={Draw}, Start={Start}).",
                query.Filter.Draw, query.Filter.Start);

            return Result<DataTableResult<BlogCategoryTrashItemDto>>.Failure(BlogCategoryErrors.ListFailed());
        }
    }
}

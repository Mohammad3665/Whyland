using Whyland.Shared.Dtos.Blog.BlogPost;

namespace Whyland.Application.Features.Admin.BlogPosts.Queries.GetDeletedForDataTable;

/// <summary>
/// Handles <see cref="GetDeletedBlogPostsForDataTableQuery"/> by delegating the page lookup to the
/// Dapper-backed query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to blog post query data.</param>
/// <param name="logger">The logger used to record infrastructure failures behind the mask.</param>
public class GetDeletedBlogPostsForDataTableQueryHandler(
    IUnitOfWork unitOfWork,
    ILogger<GetDeletedBlogPostsForDataTableQueryHandler> logger) :
    IQueryHandler<GetDeletedBlogPostsForDataTableQuery, DataTableResult<BlogPostTrashItemDto>>
{
    /// <summary>
    /// Runs the trash listing against the database and returns the paged result.
    /// </summary>
    /// <param name="query">The query carrying the DataTable filter and the picker conditions.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The paged trash rows, or an error.</returns>
    public async Task<Result<DataTableResult<BlogPostTrashItemDto>>> Handle(
        GetDeletedBlogPostsForDataTableQuery query, CancellationToken ct)
    {
        try
        {
            var result = await unitOfWork.BlogPostQueryRepository.GetDeletedForDataTableAsync(
                query.Filter, query.Filters, ct);
            return Result<DataTableResult<BlogPostTrashItemDto>>.Success(result);
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException)
                throw;

            logger.LogError(ex,
                "Trash listing failed for BlogPosts (Draw={Draw}, Start={Start}).",
                query.Filter.Draw, query.Filter.Start);

            return Result<DataTableResult<BlogPostTrashItemDto>>.Failure(BlogPostErrors.ListFailed());
        }
    }
}

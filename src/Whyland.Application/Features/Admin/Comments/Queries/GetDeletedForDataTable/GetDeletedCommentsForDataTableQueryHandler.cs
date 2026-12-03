using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetDeletedForDataTable;

/// <summary>
/// Handles <see cref="GetDeletedCommentsForDataTableQuery"/> through the Dapper read repository.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment read repository.</param>
public sealed class GetDeletedCommentsForDataTableQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetDeletedCommentsForDataTableQuery, DataTableResult<CommentTrashItemDto>>
{
    /// <summary>Reads the requested page of soft-deleted comments.</summary>
    /// <param name="query">The paging, ordering and search criteria.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The data-table envelope.</returns>
    public async Task<Result<DataTableResult<CommentTrashItemDto>>> Handle(
        GetDeletedCommentsForDataTableQuery query,
        CancellationToken ct)
        => await unitOfWork.CommentQueryRepository.GetDeletedForDataTableAsync(
            query.Filter,
            query.Filters,
            query.CourseId,
            query.BlogPostId,
            ct);
}

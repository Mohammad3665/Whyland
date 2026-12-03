using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetForDataTable;

/// <summary>
/// Handles <see cref="GetCommentsForDataTableQuery"/> through the Dapper read repository.
/// </summary>
/// <param name="unitOfWork">Gives access to the comment read repository.</param>
public sealed class GetCommentsForDataTableQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCommentsForDataTableQuery, DataTableResult<CommentListItemDto>>
{
    /// <summary>Reads the requested page of comments.</summary>
    /// <param name="query">The paging, ordering and search criteria.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The data-table envelope.</returns>
    public async Task<Result<DataTableResult<CommentListItemDto>>> Handle(
        GetCommentsForDataTableQuery query,
        CancellationToken ct)
        => await unitOfWork.CommentQueryRepository.GetForDataTableAsync(
            query.Filter,
            query.Filters,
            query.CourseId,
            query.BlogPostId,
            ct);
}

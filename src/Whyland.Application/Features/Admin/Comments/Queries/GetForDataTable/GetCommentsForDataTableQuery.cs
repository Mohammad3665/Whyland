using Whyland.Shared.Dtos.Interactions.Comment;
using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetForDataTable;

/// <summary>
/// Reads one page of comments for the admin table: excerpt, target, author and creation time.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria.</param>
/// <param name="Filters">Conditions built by the generic filter picker.</param>
public sealed record GetCommentsForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null)
    : IQuery<DataTableResult<CommentListItemDto>>;

using Whyland.Shared.Dtos.Interactions.Comment;
using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetDeletedForDataTable;

/// <summary>
/// Reads one page of soft-deleted comments for the admin trash table.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria.</param>
/// <param name="Filters">Conditions built by the generic filter picker.</param>
public sealed record GetDeletedCommentsForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null)
    : IQuery<DataTableResult<CommentTrashItemDto>>;

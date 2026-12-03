using Whyland.Shared.Dtos.Interactions.Comment;
using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetDeletedForDataTable;

/// <summary>
/// Reads one page of soft-deleted comments for the admin trash table scoped to a single course or blog post.
/// </summary>
/// <param name="Filter">Pagination, ordering and search criteria.</param>
/// <param name="Filters">Conditions built by the generic filter picker.</param>
/// <param name="CourseId">Optional course scope.</param>
/// <param name="BlogPostId">Optional blog post scope.</param>
public sealed record GetDeletedCommentsForDataTableQuery(
    DataTableFilter Filter,
    IReadOnlyList<FilterCondition>? Filters = null,
    long? CourseId = null,
    long? BlogPostId = null)
    : IQuery<DataTableResult<CommentTrashItemDto>>;

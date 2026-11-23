using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Public.Interactions.Comments.Queries.GetCourseComments;

/// <summary>
/// Reads every live comment of one course, ordered as a thread: root comments newest first and each
/// reply directly under the comment it answers.
/// </summary>
/// <param name="CourseId">The course whose comments are read.</param>
/// <param name="ViewerId">The signed-in account, used to mark the comments it may delete.</param>
public sealed record GetCourseCommentsQuery(long CourseId, Guid? ViewerId)
    : IQuery<IReadOnlyList<PublicCommentThreadItemDto>>;

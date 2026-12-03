using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Public.Interactions.Comments.Queries.GetBlogComments;

/// <summary>
/// Reads every live comment of one blog post, ordered as a thread: root comments newest first and each
/// reply directly under the comment it answers.
/// </summary>
/// <param name="BlogPostId">The blog post whose comments are read.</param>
/// <param name="ViewerId">The signed-in account, used to mark the comments it may delete.</param>
public sealed record GetBlogCommentsQuery(long BlogPostId, Guid? ViewerId)
    : IQuery<IReadOnlyList<PublicCommentThreadItemDto>>;

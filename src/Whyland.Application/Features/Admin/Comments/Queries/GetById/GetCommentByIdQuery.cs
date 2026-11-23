using Whyland.Shared.Dtos.Interactions.Comment;

namespace Whyland.Application.Features.Admin.Comments.Queries.GetById;

/// <summary>
/// Reads one comment in full for the admin details modal.
/// </summary>
/// <param name="Id">The comment identifier.</param>
public sealed record GetCommentByIdQuery(long Id) : IQuery<CommentDto>;

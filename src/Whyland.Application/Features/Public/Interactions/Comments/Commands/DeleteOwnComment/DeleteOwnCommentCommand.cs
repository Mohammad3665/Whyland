namespace Whyland.Application.Features.Public.Interactions.Comments.Commands.DeleteOwnComment;

/// <summary>
/// Removes a comment from its author's own account. The owner is decided by the handler from the
/// account that owns the row, never from anything the form sends.
/// </summary>
/// <param name="CommentId">The comment to remove.</param>
/// <param name="AuthorId">The signed-in account asking for the deletion.</param>
public sealed record DeleteOwnCommentCommand(long CommentId, Guid AuthorId) : ICommand;

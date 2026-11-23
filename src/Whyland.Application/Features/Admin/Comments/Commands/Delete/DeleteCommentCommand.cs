using Whyland.Domain.Model.Interactions.Comment.Identifiers;

namespace Whyland.Application.Features.Admin.Comments.Commands.Delete;

/// <summary>
/// Removes a comment from the admin panel, whatever account wrote it.
/// </summary>
/// <param name="Id">The comment to remove.</param>
public sealed record DeleteCommentCommand(CommentId Id) : ICommand
{
    public DeleteCommentCommand(long id) : this(CommentId.From(id)) { }
}

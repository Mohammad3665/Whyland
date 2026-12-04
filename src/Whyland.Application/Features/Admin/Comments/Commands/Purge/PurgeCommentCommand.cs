using Whyland.Domain.Model.Interactions.Comment.Identifiers;

namespace Whyland.Application.Features.Admin.Comments.Commands.Purge;

/// <summary>Command that permanently deletes a soft-deleted comment.</summary>
/// <param name="Id">The identifier of the comment to purge.</param>
public sealed record PurgeCommentCommand(CommentId Id) : ICommand
{
    /// <summary>Creates the command from a route-bound identifier.</summary>
    /// <param name="id">The raw comment identifier.</param>
    /// <returns>The resulting value.</returns>
    public PurgeCommentCommand(long id) : this(CommentId.From(id)) { }
}

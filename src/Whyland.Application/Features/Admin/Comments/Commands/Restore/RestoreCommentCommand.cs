using Whyland.Domain.Model.Interactions.Comment.Identifiers;

namespace Whyland.Application.Features.Admin.Comments.Commands.Restore;

/// <summary>Command that brings a soft-deleted comment back into the live listing.</summary>
/// <param name="Id">The identifier of the comment to restore.</param>
public sealed record RestoreCommentCommand(CommentId Id) : ICommand
{
    /// <summary>Creates the command from a route-bound identifier.</summary>
    /// <param name="id">The raw comment identifier.</param>
    /// <returns>The resulting value.</returns>
    public RestoreCommentCommand(long id) : this(CommentId.From(id)) { }
}

using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using CommentEntity = Whyland.Domain.Model.Interactions.Comment.Entities.Comment;

namespace Whyland.Domain.Model.Interactions.Comment.Repositories;

/// <summary>
/// Command-side repository for the Comment aggregate.
/// Implemented with EF Core (change tracking); persistence goes through
/// <c>IUnitOfWork.SaveAsync()</c> — this interface never saves on its own.
/// </summary>
public interface ICommentCommandRepository
{
    /// <summary>Returns the tracked comment, or null if not found (soft-deleted rows are hidden).</summary>
    /// <param name="id">Comment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<CommentEntity?> GetByIdAsync(CommentId id, CancellationToken ct = default);

    /// <summary>
    /// Returns the tracked comment only when it sits in the trash.
    /// </summary>
    /// <param name="id">Comment identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<CommentEntity?> GetDeletedByIdAsync(CommentId id, CancellationToken ct = default);

    /// <summary>Stages a new comment; persisted on SaveAsync.</summary>
    /// <param name="comment">The comment to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(CommentEntity comment, CancellationToken ct = default);

    /// <summary>Marks the comment as soft-deleted (hidden by the global query filter).</summary>
    /// <param name="comment">The tracked comment to soft-delete.</param>
    void SoftDelete(CommentEntity comment);

    /// <summary>Clears the deletion stamp so the comment returns to the live listing.</summary>
    /// <param name="comment">The tracked, deleted comment to bring back.</param>
    void Restore(CommentEntity comment);

    /// <summary>Stages the row for a permanent delete; persisted on SaveAsync.</summary>
    /// <param name="comment">The tracked, deleted comment to remove for good.</param>
    void Purge(CommentEntity comment);
}

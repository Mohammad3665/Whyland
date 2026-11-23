using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Repositories;
using CommentEntity = Whyland.Domain.Model.Interactions.Comment.Entities.Comment;

namespace Whyland.Infrastructure.Persistence.Repositories.Interactions.Comment;

/// <summary>
/// The EF Core command repository for the <c>Comment</c> aggregate, backed by the shared
/// scoped <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.
/// </summary>
public class CommentCommandRepository(WhylandDbContext context) : ICommentCommandRepository
{
    public Task<CommentEntity?> GetByIdAsync(CommentId id, CancellationToken ct = default)
        => context.Comments.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<CommentEntity?> GetDeletedByIdAsync(CommentId id, CancellationToken ct = default)
        => context.Comments.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    public async Task AddAsync(CommentEntity comment, CancellationToken ct = default)
        => await context.Comments.AddAsync(comment, ct);

    public void SoftDelete(CommentEntity comment) => comment.MarkDeleted();

    public void Restore(CommentEntity comment) => comment.Restore();

    public void Purge(CommentEntity comment) => context.Comments.Remove(comment);
}

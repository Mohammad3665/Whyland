using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Repositories;
using CommentEntity = Whyland.Domain.Model.Interactions.Comment.Entities.Comment;

namespace Whyland.Infrastructure.Persistence.Repositories.Interactions.Comment;

/// <summary>The EF Core command repository for the <c>Comment</c> aggregate, backed by the shared scoped <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.</summary>
public class CommentCommandRepository(WhylandDbContext context) : ICommentCommandRepository
{
    /// <inheritdoc/>
    public Task<CommentEntity?> GetByIdAsync(CommentId id, CancellationToken ct = default)
        => context.Comments.FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <inheritdoc/>
    public Task<CommentEntity?> GetDeletedByIdAsync(CommentId id, CancellationToken ct = default)
        => context.Comments.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    /// <inheritdoc/>
    public async Task AddAsync(CommentEntity comment, CancellationToken ct = default)
        => await context.Comments.AddAsync(comment, ct);

    /// <inheritdoc/>
    public void SoftDelete(CommentEntity comment) => comment.MarkDeleted();

    /// <inheritdoc />
    public async Task SoftDeleteSubtreeAsync(CommentEntity comment, CancellationToken ct = default)
    {
        comment.MarkDeleted();

        var descendants = await CollectDescendantsAsync(comment.Id, includeDeleted: false, ct);
        foreach (var child in descendants)
            child.MarkDeleted();
    }

    /// <inheritdoc/>
    public void Restore(CommentEntity comment) => comment.Restore();

    /// <inheritdoc/>
    public void Purge(CommentEntity comment) => context.Comments.Remove(comment);

    /// <inheritdoc />
    public async Task PurgeSubtreeAsync(CommentEntity comment, CancellationToken ct = default)
    {
        // Self-referencing ParentId uses DeleteBehavior.Restrict, so remove descendants deepest-first.
        var descendants = await CollectDescendantsAsync(comment.Id, includeDeleted: true, ct);
        for (var i = descendants.Count - 1; i >= 0; i--)
            context.Comments.Remove(descendants[i]);

        context.Comments.Remove(comment);
    }

    /// <summary>Collects descendants breadth-first (shallowest first) with cycle protection.</summary>
    /// <param name="rootId">The root id.</param>
    /// <param name="includeDeleted">The include deleted.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The comment together with every reply below it.</returns>
    private async Task<List<CommentEntity>> CollectDescendantsAsync(
        CommentId rootId,
        bool includeDeleted,
        CancellationToken ct)
    {
        var result = new List<CommentEntity>();
        var visited = new HashSet<CommentId> { rootId };
        var frontier = new List<CommentId> { rootId };

        while (frontier.Count > 0)
        {
            var batch = frontier.Select(x => (CommentId?)x).ToList();

            var query = includeDeleted
                ? context.Comments.IgnoreQueryFilters()
                : context.Comments;

            var children = await query
                .Where(x => x.ParentId != null && batch.Contains(x.ParentId))
                .ToListAsync(ct);

            frontier = [];
            foreach (var child in children)
            {
                if (!visited.Add(child.Id))
                    continue;

                result.Add(child);
                frontier.Add(child.Id);
            }
        }

        return result;
    }
}

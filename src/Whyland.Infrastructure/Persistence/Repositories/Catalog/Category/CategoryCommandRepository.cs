using CategoryEntity = Whyland.Domain.Model.Catalog.Category.Entities.Category;

namespace Whyland.Infrastructure.Persistence.Repositories.Catalog.Category;

/// <summary>The EF Core command repository for the <c>Category</c> aggregate, backed by the shared scoped <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.</summary>
public class CategoryCommandRepository(WhylandDbContext context) : ICategoryCommandRepository
{
    #region Sibling groups

    /// <summary>The value a null <see cref="CategoryEntity.ParentId"/> is folded into when rows are grouped by parent.</summary>
    private static readonly CategoryId NoParent = CategoryId.From(0L);

    #endregion

    #region Live rows

    /// <summary>The rows the catalogue still shows.</summary>
    private IQueryable<CategoryEntity> Live => context.Categories.Where(x => !x.IsDeleted);

    #endregion

    #region Reads

    /// <inheritdoc/>
    public Task<CategoryEntity?> GetByIdAsync(CategoryId id, CancellationToken ct = default)
        => Live.FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <summary>Reads one trashed row.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public Task<CategoryEntity?> GetDeletedByIdAsync(CategoryId id, CancellationToken ct = default)
        => context.Categories.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<CategoryEntity>> GetLiveAllAsync(CancellationToken ct = default)
        => await Live
            .OrderBy(x => x.ParentId ?? NoParent)
            .ThenBy(x => x.DisplayOrder)
            .ToListAsync(ct);

    /// <inheritdoc/>
    public Task<bool> IsNameTakenAsync(
        string name,
        CategoryId? parentId,
        CategoryId? excludeId = null,
        CancellationToken ct = default)
    {
        // Request numbers become identifiers at the handler, once, so the query compares keys.
        var group = parentId ?? NoParent;
        var excluded = excludeId is { } skip ? skip : (CategoryId?)null;

        return Live.AsNoTracking()
            .AnyAsync(
                x => x.Name == name &&
                     (x.ParentId ?? NoParent) == group &&
                     (excluded == null || x.Id != excluded),
                ct);
    }

    #endregion

    #region Writes

    /// <inheritdoc/>
    public async Task AddAsync(CategoryEntity category, CancellationToken ct = default)
        => await context.Categories.AddAsync(category, ct);

    /// <inheritdoc/>
    public void Update(CategoryEntity category)
        => context.Entry(category).State = EntityState.Modified;

    /// <inheritdoc/>
    public void SoftDelete(CategoryEntity category) => category.MarkDeleted();

    /// <inheritdoc/>
    public void Restore(CategoryEntity category) => category.Restore();

    /// <inheritdoc/>
    public void Purge(CategoryEntity category) => context.Categories.Remove(category);

    /// <inheritdoc/>
    public async Task<int> DeactivateDescendantsAsync(CategoryId id, CancellationToken ct = default)
    {
        // One read of the whole tree, then a walk of it: the depth is capped at three levels, so
        // this is a handful of rows and no recursive SQL.
        var all = await Live.ToListAsync(ct);
        var byParent = all.ToLookup(x => x.ParentId ?? NoParent);

        var root = id;
        var pending = new Queue<CategoryId>([root]);
        var seen = new HashSet<CategoryId> { root };
        var count = 0;

        while (pending.Count > 0)
        {
            foreach (var child in byParent[pending.Dequeue()])
            {
                if (!seen.Add(child.Id))
                    continue;

                if (child.IsActive)
                {
                    child.Deactivate();
                    count++;
                }

                pending.Enqueue(child.Id);
            }
        }

        return count;
    }

    #endregion

    #region Ordering

    /// <inheritdoc/>
    public async Task ReorderAsync(IReadOnlyList<CategoryId> orderedIds, CancellationToken ct = default)
    {
        if (orderedIds.Count == 0)
            return;

        var ids = orderedIds.ToList();

        var rows = await Live
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        // The next free slot per sibling group, in the order the groups appear in the visual list.
        var nextOrderByGroup = new Dictionary<CategoryId, int>();

        foreach (var id in ids)
        {
            if (!rows.TryGetValue(id, out var category))
                continue;

            var group = category.ParentId ?? NoParent;
            var next = nextOrderByGroup.TryGetValue(group, out var last) ? last + 1 : 1;
            nextOrderByGroup[group] = next;

            category.SetDisplayOrder(next);
        }
    }

    /// <inheritdoc/>
    public async Task RenumberAsync(CancellationToken ct = default)
    {
        var categories = await Live
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

        foreach (var group in categories.GroupBy(x => x.ParentId ?? NoParent))
        {
            var order = 1;
            foreach (var category in group)
            {
                category.SetDisplayOrder(order++);
            }
        }
    }

    #endregion
}

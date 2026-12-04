using CourseSectionEntity = Whyland.Domain.Model.Catalog.CourseSection.Entities.CourseSection;

namespace Whyland.Infrastructure.Persistence.Repositories.Catalog.CourseSection;

/// <summary>The EF Core command repository for the <c>CourseSection</c> aggregate, backed by the shared scoped <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.</summary>
/// <param name="context">The scoped EF Core context the repository stages changes on.</param>
public sealed class CourseSectionCommandRepository(WhylandDbContext context) : ICourseSectionCommandRepository
{
    /// <summary>Stages a new section; persisted on SaveAsync.</summary>
    /// <param name="section">The section to add.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task AddAsync(CourseSectionEntity section, CancellationToken ct = default)
        => await context.CourseSections.AddAsync(section, ct);

    /// <summary>Returns the tracked section, or null if not found.</summary>
    /// <param name="id">Section identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public Task<CourseSectionEntity?> GetByIdAsync(CourseSectionId id, CancellationToken ct = default)
        => context.CourseSections.FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <summary>Reads one trashed section, lifting the global soft-delete filter.</summary>
    /// <param name="id">Section identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public Task<CourseSectionEntity?> GetDeletedByIdAsync(CourseSectionId id, CancellationToken ct = default)
        => context.CourseSections.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDeleted, ct);

    /// <summary>Reads the section with every child row, deleted ones included, for a permanent delete.</summary>
    /// <param name="id">Section identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public Task<CourseSectionEntity?> GetForPurgeAsync(
        CourseSectionId id,
        CancellationToken ct = default)
        => context.CourseSections.IgnoreQueryFilters()
            .Include(x => x.Episodes).ThenInclude(e => e.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <summary>Reads the section with every live episode and its attachments.</summary>
    /// <param name="id">Section identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    public Task<CourseSectionEntity?> GetWithEpisodesAsync(
        CourseSectionId id,
        CancellationToken ct = default)
        => context.CourseSections
            .Include(x => x.Episodes).ThenInclude(e => e.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    /// <summary>Stages an existing section for update; persisted on SaveAsync.</summary>
    /// <param name="section">The tracked section to update.</param>
    public void Update(CourseSectionEntity section)
        => context.Entry(section).State = EntityState.Modified;

    /// <summary>Marks the section as soft-deleted (hidden by the global query filter).</summary>
    /// <param name="section">The tracked section to soft-delete.</param>
    public void SoftDelete(CourseSectionEntity section) => section.MarkDeleted();

    /// <summary>Stages the deletion stamp on the section, its episodes and their attachments. Removing a section without its playlist would leave live episodes with no visible section.</summary>
    /// <param name="section">The tracked section loaded with its episodes.</param>
    public void SoftDeleteCascade(CourseSectionEntity section)
    {
        section.MarkDeleted();

        foreach (var episode in section.Episodes)
        {
            episode.MarkDeleted();

            foreach (var attachment in episode.Attachments)
                attachment.MarkDeleted();
        }
    }

    /// <summary>Clears the section's deletion stamp.</summary>
    /// <param name="section">The tracked section to restore.</param>
    public void Restore(CourseSectionEntity section) => section.Restore();

    /// <summary>Removes the section row; the database cascade removes its episodes.</summary>
    /// <param name="section">The tracked section to purge.</param>
    public void Purge(CourseSectionEntity section) => context.CourseSections.Remove(section);

    /// <summary>Checks whether the section still has a live episode.</summary>
    /// <param name="sectionId">Section identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the section still has a live episode.</returns>
    public Task<bool> HasEpisodesAsync(CourseSectionId sectionId, CancellationToken ct = default)
        => context.Episodes.AnyAsync(x => x.SectionId == sectionId, ct);

    /// <summary>Stages the new display-order sequence for one course; persisted on SaveAsync.</summary>
    /// <param name="courseId">The course whose curriculum is reordered.</param>
    /// <param name="orderedIds">The section ids in the desired order (index + 1 becomes DisplayOrder).</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task ReorderAsync(
        CourseId courseId,
        IReadOnlyList<CourseSectionId> orderedIds,
        CancellationToken ct = default)
    {
        if (orderedIds.Count == 0)
            return;

        var ids = orderedIds.ToList();

        // Load only the affected, live rows; unknown ids are silently skipped.
        var rows = await context.CourseSections
            .Where(x => x.CourseId == courseId && ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        for (var i = 0; i < ids.Count; i++)
            if (rows.TryGetValue(ids[i], out var section))
                section.SetDisplayOrder(i + 1);
    }

    /// <summary>Stages a compaction of DisplayOrder to an unbroken 1..n sequence for one course (global query filter excludes soft-deleted rows); persisted on SaveAsync.</summary>
    /// <param name="courseId">The course whose curriculum is renumbered.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task RenumberAsync(CourseId courseId, CancellationToken ct = default)
    {
        var course = courseId;

        var rows = await context.CourseSections
            .Where(x => x.CourseId == course)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

        for (var i = 0; i < rows.Count; i++)
            rows[i].SetDisplayOrder(i + 1);
    }
}

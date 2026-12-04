using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;

namespace Whyland.Domain.Model.Catalog.Course.Repositories;

/// <summary>Command-side repository for the <see cref="CourseEntity"/> aggregate.</summary>
public interface ICourseCommandRepository
{
    #region Reads

    /// <summary>Returns the tracked course together with its category and instructor links, or null when there is none with that identifier.</summary>
    /// <param name="id">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The tracked course, or null if not found.</returns>
    Task<CourseEntity?> GetByIdAsync(CourseId id, CancellationToken ct = default);

    /// <summary>Whether another live course already uses this slug. A deleted course frees its slug for a new row, matching the filtered unique index.</summary>
    /// <param name="slug">The slug to look for.</param>
    /// <param name="excludeId">A row that must not count against itself, when editing.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when another live course already uses the slug.</returns>
    Task<bool> IsSlugTakenAsync(string slug, CourseId? excludeId = null, CancellationToken ct = default);

    /// <summary>Returns one trashed course, lifting the soft-delete filter so restore and purge can see it.</summary>
    /// <param name="id">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CourseEntity?> GetDeletedByIdAsync(CourseId id, CancellationToken ct = default);

    /// <summary>Returns the course with every child row — deleted ones included — so a permanent delete can also remove the files those rows point at.</summary>
    /// <param name="id">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CourseEntity?> GetForPurgeAsync(CourseId id, CancellationToken ct = default);

    /// <summary>Returns the course with its whole curriculum (sections, episodes, attachments) and FAQs loaded.</summary>
    /// <param name="id">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<CourseEntity?> GetWithCurriculumAsync(CourseId id, CancellationToken ct = default);

    #endregion

    #region Writes

    /// <summary>Stages a new course; persisted on SaveAsync.</summary>
    /// <param name="course">The course to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(CourseEntity course, CancellationToken ct = default);

    /// <summary>Stages an existing course for update; persisted on SaveAsync.</summary>
    /// <param name="course">The tracked course to update.</param>
    void Update(CourseEntity course);

    /// <summary>Marks the course as soft-deleted (hidden by the global query filter).</summary>
    /// <param name="course">The tracked course to soft-delete.</param>
    void SoftDelete(CourseEntity course);

    /// <summary>Marks the course and every child row (FAQ, section, episode, attachment) as deleted.</summary>
    /// <param name="course">The tracked course loaded through <see cref="GetWithCurriculumAsync"/>.</param>
    void SoftDeleteCascade(CourseEntity course);

    /// <summary>Clears the course's deletion stamp.</summary>
    /// <param name="course">The tracked course to restore.</param>
    void Restore(CourseEntity course);

    /// <summary>Removes the course for good; the database cascades its children.</summary>
    /// <param name="course">The tracked course to purge.</param>
    void Purge(CourseEntity course);

    #endregion
}

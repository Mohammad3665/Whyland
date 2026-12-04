using Whyland.Shared.Dtos.Catalog.CourseFaq;

namespace Whyland.Domain.Model.Catalog.CourseFaq.Repositories;

/// <summary>Query-side repository for the <see cref="CourseFaq"/> aggregate. Implemented with Dapper for lightweight, non-tracked read queries.</summary>
public interface ICourseFaqQueryRepository
{
    /// <summary>Returns every live FAQ of a course ordered by DisplayOrder.</summary>
    /// <param name="courseId">The course whose FAQ items are read.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Read-only list of the course FAQ items ordered by DisplayOrder.</returns>
    Task<IReadOnlyList<CourseFaqListItemDto>> GetForCourseAsync(
        CourseId courseId,
        CancellationToken ct = default);

    /// <summary>Returns the soft-deleted questions of one course, newest deletion first.</summary>
    /// <param name="courseId">The course whose trashed questions are read.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The soft-deleted course FAQ items.</returns>
    Task<IReadOnlyList<CourseFaqTrashItemDto>> GetDeletedAsync(
        CourseId courseId,
        CancellationToken ct = default);
}

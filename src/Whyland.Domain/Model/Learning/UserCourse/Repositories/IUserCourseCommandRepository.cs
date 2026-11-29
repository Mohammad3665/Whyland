using UserCourseEntity = Whyland.Domain.Model.Learning.UserCourse.Entities.UserCourse;

namespace Whyland.Domain.Model.Learning.UserCourse.Repositories;

/// <summary>
/// Command-side repository for the enrollment records that grant course access (s9.1).
/// </summary>
public interface IUserCourseCommandRepository
{
    /// <summary>
    /// Whether the account already owns the course. Checked before granting, so a replayed payment
    /// callback never attempts a duplicate insert (s9.2, s9.10).
    /// </summary>
    /// <param name="userId">The account.</param>
    /// <param name="courseId">The course.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<bool> ExistsAsync(UserId userId, CourseId courseId, CancellationToken ct = default);

    /// <summary>Stages a new enrollment; persisted on SaveAsync.</summary>
    /// <param name="userCourse">The enrollment to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(UserCourseEntity userCourse, CancellationToken ct = default);
}

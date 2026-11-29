using Whyland.Domain.Model.Learning.UserCourse.Repositories;
using UserCourseEntity = Whyland.Domain.Model.Learning.UserCourse.Entities.UserCourse;

namespace Whyland.Infrastructure.Persistence.Repositories.Learning.UserCourse;

/// <summary>
/// The EF Core command repository for the enrollment records that grant course access (s9.1).
/// </summary>
public sealed class UserCourseCommandRepository(WhylandDbContext context) : IUserCourseCommandRepository
{
    /// <inheritdoc />
    public Task<bool> ExistsAsync(UserId userId, CourseId courseId, CancellationToken ct = default) =>
        context.UserCourses.AnyAsync(x => x.UserId == userId && x.CourseId == courseId, ct);

    /// <inheritdoc />
    public async Task AddAsync(UserCourseEntity userCourse, CancellationToken ct = default) =>
        await context.UserCourses.AddAsync(userCourse, ct);
}

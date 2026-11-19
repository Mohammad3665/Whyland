namespace Whyland.Application.Features.Profile.Queries.GetCourses;

/// <summary>
/// Handles <see cref="GetProfileCoursesQuery"/> by reading the account's purchases through the
/// profile query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfileCoursesQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfileCoursesQuery, IReadOnlyList<ProfileCourseItemDto>>
{
    /// <summary>Returns the purchased courses, newest first.</summary>
    /// <param name="query">The query naming the account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The list of purchased courses.</returns>
    public async Task<Result<IReadOnlyList<ProfileCourseItemDto>>> Handle(
        GetProfileCoursesQuery query,
        CancellationToken ct)
    {
        var courses = await unitOfWork.ProfileQueryRepository.GetCoursesAsync(query.UserId, ct);
        return Result<IReadOnlyList<ProfileCourseItemDto>>.Success(courses);
    }
}

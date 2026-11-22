using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Profile.Queries.GetCourses;

/// <summary>
/// Handles <see cref="GetProfileCoursesQuery"/> by reading one page of the account's purchases through
/// the profile query repository.
/// </summary>
/// <param name="unitOfWork">The unit of work providing access to profile query data.</param>
public sealed class GetProfileCoursesQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetProfileCoursesQuery, PagedResult<ProfileCourseItemDto>>
{
    /// <summary>Returns the requested page of purchased courses, newest first.</summary>
    /// <param name="query">The query naming the account and the page.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The page of purchased courses and how many there are in total.</returns>
    public async Task<Result<PagedResult<ProfileCourseItemDto>>> Handle(
        GetProfileCoursesQuery query,
        CancellationToken ct)
    {
        var page = ProfileListPaging.NormalizePage(query.Page);

        var courses = await unitOfWork.ProfileQueryRepository.GetCoursesAsync(
            query.UserId, page, ProfileListPaging.PageSize, ct);

        // A page past the end reads nothing; answering with the last real page keeps the list visible
        // instead of showing the empty state for an account that owns courses.
        if (courses.Items.Count == 0 && courses.TotalCount > 0 && courses.Page > 1)
            courses = await unitOfWork.ProfileQueryRepository.GetCoursesAsync(
                query.UserId, courses.TotalPages, ProfileListPaging.PageSize, ct);

        return Result<PagedResult<ProfileCourseItemDto>>.Success(courses);
    }
}

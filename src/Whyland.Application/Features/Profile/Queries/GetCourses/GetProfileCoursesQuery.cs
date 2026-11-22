using Whyland.Shared.Filters;

namespace Whyland.Application.Features.Profile.Queries.GetCourses;

/// <summary>
/// Query that returns one page of the courses the signed-in account owns, for the «دوره‌های خریداری
/// شده» page.
/// </summary>
/// <param name="UserId">The account whose purchases are read.</param>
/// <param name="Page">The one-based page to read; the lists are paged on the server.</param>
public sealed record GetProfileCoursesQuery(UserId UserId, int Page = 1)
    : IQuery<PagedResult<ProfileCourseItemDto>>;

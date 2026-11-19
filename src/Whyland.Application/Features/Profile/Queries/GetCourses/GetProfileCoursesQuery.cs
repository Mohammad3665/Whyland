namespace Whyland.Application.Features.Profile.Queries.GetCourses;

/// <summary>
/// Query that returns the courses the signed-in account owns, for the «دوره‌های خریداری شده» page.
/// </summary>
/// <param name="UserId">The account whose purchases are read.</param>
public sealed record GetProfileCoursesQuery(UserId UserId) : IQuery<IReadOnlyList<ProfileCourseItemDto>>;

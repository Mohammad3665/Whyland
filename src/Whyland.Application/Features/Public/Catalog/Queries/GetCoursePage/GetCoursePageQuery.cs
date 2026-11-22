using Whyland.Shared.Dtos.Catalog.PublicCourse;

namespace Whyland.Application.Features.Public.Catalog.Queries.GetCoursePage;

/// <summary>
/// Reads one published course page by its slug, together with what the signed-in visitor may watch
/// and whether the course is already on their wishlist.
/// </summary>
/// <param name="Slug">The URL segment of the course.</param>
/// <param name="UserId">The signed-in account, or null for an anonymous visitor.</param>
/// <param name="IsStaff">Whether the caller holds the course-management permission.</param>
/// <param name="EpisodeId">The episode the visitor asked the player to open, when any.</param>
public sealed record GetCoursePageQuery(
    string Slug,
    UserId? UserId,
    bool IsStaff,
    long? EpisodeId = null) : IQuery<PublicCoursePageDto>;

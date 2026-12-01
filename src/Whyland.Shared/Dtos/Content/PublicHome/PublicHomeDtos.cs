using Whyland.Shared.Dtos.Blog.PublicBlog;
using Whyland.Shared.Dtos.Catalog.PublicCourse;

namespace Whyland.Shared.Dtos.Content.PublicHome;

/// <summary>
/// Everything the landing page shows from the database: the category strip, the featured courses and
/// the latest articles. The remaining sections are fixed marketing content.
/// </summary>
/// <param name="Categories">Active categories with their published course counts.</param>
/// <param name="FeaturedCourses">The promoted courses; empty when nothing is promoted.</param>
/// <param name="LatestPosts">The newest published blog posts.</param>
public sealed record PublicHomePageDto(
    IReadOnlyList<PublicCourseCategoryDto> Categories,
    IReadOnlyList<PublicCourseCardDto> FeaturedCourses,
    IReadOnlyList<PublicBlogCardDto> LatestPosts);

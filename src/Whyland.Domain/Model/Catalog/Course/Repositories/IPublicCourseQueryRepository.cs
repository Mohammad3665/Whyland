using Whyland.Shared.Dtos.Catalog.PublicCourse;
using Whyland.Shared.Filters;

namespace Whyland.Domain.Model.Catalog.Course.Repositories;

/// <summary>Read side of the public catalog: the published course listing with its sidebars, and one published course page with its curriculum, instructors and FAQs.</summary>
/// <remarks>Every statement is limited to published, non-deleted rows.</remarks>
public interface IPublicCourseQueryRepository
{
    /// <summary>Returns one page of the published catalog under the requested criteria.</summary>
    /// <param name="criteria">Paging, search, sort, sidebar selection and generic conditions.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page of course cards, with the total number of matching courses.</returns>
    Task<PagedResult<PublicCourseCardDto>> GetCatalogAsync(
        PublicCourseCatalogCriteria criteria,
        CancellationToken ct = default);

    /// <summary>Returns the sidebar entries and the price counts of the published catalog: categories and instructors that actually hold a published course, and how many courses are free and paid.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The catalog sidebar entries and the price counts behind them.</returns>
    Task<PublicCourseCatalogSidebarDto> GetCatalogSidebarAsync(CancellationToken ct = default);

    /// <summary>Returns one published course by its slug, or null when it is not public.</summary>
    /// <param name="slug">The URL segment of the course.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<PublicCourseHeaderDto?> GetHeaderAsync(string slug, CancellationToken ct = default);

    /// <summary>Returns the live sections and episodes of a course, in display order.</summary>
    /// <param name="courseId">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The sections of the course in display order.</returns>
    Task<IReadOnlyList<PublicCourseSectionDto>> GetSectionsAsync(
        CourseId courseId,
        CancellationToken ct = default);

    /// <summary>Returns the instructors assigned to a course with their public profile data.</summary>
    /// <param name="courseId">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The instructors teaching the course.</returns>
    Task<IReadOnlyList<PublicCourseInstructorDetailsDto>> GetInstructorsAsync(
        CourseId courseId,
        CancellationToken ct = default);

    /// <summary>Returns the active, non-deleted FAQs of a course in display order.</summary>
    /// <param name="courseId">Course identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The FAQ items shown on the course page.</returns>
    Task<IReadOnlyList<PublicCourseFaqDto>> GetFaqsAsync(
        CourseId courseId,
        CancellationToken ct = default);

    /// <summary>Whether the identifier names a published, non-deleted course.</summary>
    /// <param name="courseId">Course being checked.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the id names a published course.</returns>
    Task<bool> ExistsPublishedAsync(CourseId courseId, CancellationToken ct = default);

    /// <summary>Whether the account owns the course through a purchase.</summary>
    /// <param name="courseId">Course being checked.</param>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the account owns the course.</returns>
    Task<bool> IsEnrolledAsync(CourseId courseId, UserId userId, CancellationToken ct = default);

    /// <summary>Whether the account already put the course on its wishlist.</summary>
    /// <param name="courseId">Course being checked.</param>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when the course is already on the account's wishlist.</returns>
    Task<bool> IsInWishlistAsync(CourseId courseId, UserId userId, CancellationToken ct = default);

    /// <summary>Returns the course and the free-preview flag of one episode, or null when the episode does not belong to a live section. Used to decide whether a progress report may be stored.</summary>
    /// <param name="episodeId">The episode being checked.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<PublicEpisodeAccessDto?> GetEpisodeAccessAsync(long episodeId, CancellationToken ct = default);

    /// <summary>Returns where the account stopped watching one episode, in whole seconds, or null when it never reported a position. The player resumes from this point.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="episodeId">The episode being opened.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<int?> GetWatchedPositionAsync(UserId userId, long episodeId, CancellationToken ct = default);

    /// <summary>Returns the account's playback row for every episode of a course it has touched, keyed by the episode id.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="courseId">The course whose episodes are read.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The account's progress for each episode it has touched, keyed by episode id.</returns>
    Task<IReadOnlyDictionary<long, PublicEpisodeProgressDto>> GetEpisodeProgressAsync(
        UserId userId,
        CourseId courseId,
        CancellationToken ct = default);
}

/// <summary>What an account has done with one episode of a course.</summary>
/// <param name="EpisodeId">The episode the row belongs to.</param>
/// <param name="IsCompleted">Whether the completion threshold was passed.</param>
/// <param name="PositionSeconds">The last stored playback position, in whole seconds.</param>
/// <param name="LastWatchedAt">The UTC time of the last reported playback, or null when none was.</param>
public sealed record PublicEpisodeProgressDto(
    long EpisodeId,
    bool IsCompleted,
    int PositionSeconds,
    DateTime? LastWatchedAt);

/// <summary>The sidebar entries and price counts of the published catalog.</summary>
/// <param name="Categories">Categories that hold at least one published course.</param>
/// <param name="Instructors">Instructors that teach at least one published course.</param>
/// <param name="FreeCount">Published courses with no price.</param>
/// <param name="PaidCount">Published courses with a price.</param>
/// <param name="TotalCount">All published courses.</param>
public sealed record PublicCourseCatalogSidebarDto(
    IReadOnlyList<PublicCourseCategoryDto> Categories,
    IReadOnlyList<PublicCourseInstructorDto> Instructors,
    int FreeCount,
    int PaidCount,
    int TotalCount);

using Whyland.Shared.Enums;
using Whyland.Shared.Filters;

namespace Whyland.Shared.Dtos.Catalog.PublicCourse;

#region Filters

/// <summary>
/// The names a generic condition on the public listing may target: the properties a visitor
/// actually filters by. Identifiers, slugs, audit columns and the visibility status are absent on
/// purpose, and the repository drops any condition that names something outside this set.
/// </summary>
public static class PublicCourseFilterProperties
{
    /// <summary>The full set of filterable public properties.</summary>
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Name", "ShortDescription", "Price", "IsFree", "IsFeatured", "IsAmazing",
        "CategoryId", "InstructorProfileId",
    };
}

#endregion

#region Listing

/// <summary>
/// One course as the public listing card shows it: the cover, the names, the price the checkout would
/// charge and the counts the card prints.
/// </summary>
/// <param name="Id">Course identifier.</param>
/// <param name="Name">Course name.</param>
/// <param name="ShortDescription">The excerpt shown under the name.</param>
/// <param name="Slug">URL segment of the course page.</param>
/// <param name="ImageUrl">Public URL of the cover, or null when none is stored.</param>
/// <param name="InstructorNames">Instructors as one cell, or null when none is assigned.</param>
/// <param name="CategoryNames">Categories as one cell, or null when none is assigNed.</param>
/// <param name="Price">Stored price; null means the course is free.</param>
/// <param name="FinalPrice">Price after the course-level discount; null when free.</param>
/// <param name="IsFeatured">Whether the course is promoted as featured.</param>
/// <param name="IsAmazing">Whether the course is in the promotional deals section.</param>
/// <param name="EpisodeCount">Number of live episodes.</param>
/// <param name="StudentCount">Number of accounts that bought the course.</param>
/// <param name="DurationMinutes">Total duration of the live episodes, in whole minutes.</param>
public sealed record PublicCourseCardDto(
    long Id,
    string Name,
    string ShortDescription,
    string Slug,
    string? ImageUrl,
    string? InstructorNames,
    string? CategoryNames,
    decimal? Price,
    decimal? FinalPrice,
    bool IsFeatured,
    bool IsAmazing,
    int EpisodeCount,
    int StudentCount,
    int DurationMinutes);

/// <summary>One entry of the category sidebar, with how many published courses it holds.</summary>
/// <param name="Id">Category identifier.</param>
/// <param name="Name">Category name.</param>
/// <param name="LatinName">Latin equivalent of the name, used to pick the card icon.</param>
/// <param name="CourseCount">Number of published courses in the category.</param>
public sealed record PublicCourseCategoryDto(long Id, string Name, string LatinName, int CourseCount);

/// <summary>One entry of the instructor sidebar, with how many published courses they teach.</summary>
/// <param name="Id">Instructor profile identifier.</param>
/// <param name="Name">Full name of the instructor.</param>
/// <param name="CourseCount">Number of published courses the instructor teaches.</param>
public sealed record PublicCourseInstructorDto(Guid Id, string Name, int CourseCount);

/// <summary>One value a public filter field offers in the picker.</summary>
/// <param name="Value">The value sent in the condition.</param>
/// <param name="Label">The text the reader sees.</param>
public sealed record PublicCourseFilterOptionDto(string Value, string Label);

/// <summary>
/// One field the public listing can be filtered on: only the properties a visitor actually uses,
/// never identifiers, audit columns or the visibility status.
/// </summary>
/// <param name="Property">Name the repository resolves against its whitelist.</param>
/// <param name="Label">Persian label shown in the picker.</param>
/// <param name="Kind">Input kind: text, number or select.</param>
/// <param name="Operators">Operators this field accepts.</param>
/// <param name="Options">Closed values for a select field; empty when the value is typed.</param>
public sealed record PublicCourseFilterFieldDto(
    string Property,
    string Label,
    string Kind,
    IReadOnlyList<string> Operators,
    IReadOnlyList<PublicCourseFilterOptionDto>? Options = null);

/// <summary>
/// Everything the listing page renders in one answer: the page of cards, the two sidebars, the price
/// counts and the fields the generic picker offers.
/// </summary>
/// <param name="Courses">The requested page of courses.</param>
/// <param name="Categories">Categories with their published course counts.</param>
/// <param name="Instructors">Instructors with their published course counts.</param>
/// <param name="FreeCount">Published courses with no price.</param>
/// <param name="PaidCount">Published courses with a price.</param>
/// <param name="TotalCount">All published courses.</param>
/// <param name="FilterFields">Fields the generic filter picker offers.</param>
public sealed record PublicCourseCatalogDto(
    PagedResult<PublicCourseCardDto> Courses,
    IReadOnlyList<PublicCourseCategoryDto> Categories,
    IReadOnlyList<PublicCourseInstructorDto> Instructors,
    int FreeCount,
    int PaidCount,
    int TotalCount,
    IReadOnlyList<PublicCourseFilterFieldDto> FilterFields);

/// <summary>
/// The criteria one read of the public listing applies. The repository resolves every name against
/// its public whitelist, so an unknown property or sort key is dropped instead of reaching the SQL.
/// </summary>
/// <param name="Page">One-based page number, already normalized.</param>
/// <param name="PageSize">Rows per page, already normalized.</param>
/// <param name="Search">Free text matched against the name and the excerpt.</param>
/// <param name="Sort">Sort key: newest, oldest, cheapest, expensive or popular.</param>
/// <param name="CategoryId">Optional category the course must belong to.</param>
/// <param name="InstructorProfileId">Optional instructor the course must be taught by.</param>
/// <param name="PriceMode">all, free or paid.</param>
/// <param name="Filters">Generic field/operator/value conditions from the picker.</param>
public sealed record PublicCourseCatalogCriteria(
    int Page,
    int PageSize,
    string? Search,
    string? Sort,
    long? CategoryId,
    Guid? InstructorProfileId,
    string? PriceMode,
    IReadOnlyList<FilterCondition>? Filters);

#endregion

#region Course page

/// <summary>The header row of one published course.</summary>
/// <param name="Id">Course identifier.</param>
/// <param name="Name">Course name.</param>
/// <param name="ShortDescription">The excerpt shown in listings.</param>
/// <param name="Description">The sanitized rich description, or null when empty.</param>
/// <param name="Slug">URL segment of the course page.</param>
/// <param name="ImageUrl">Public URL of the cover, or null when none is stored.</param>
/// <param name="Price">Stored price; null means the course is free.</param>
/// <param name="FinalPrice">Price after the course-level discount; null when free.</param>
/// <param name="IsSaleActive">Whether the course can currently be purchased.</param>
/// <param name="IsFeatured">Whether the course is promoted as featured.</param>
/// <param name="IsAmazing">Whether the course is in the promotional deals section.</param>
/// <param name="CategoryNames">Categories as one cell, or null.</param>
/// <param name="InstructorNames">Instructors as one cell, or null.</param>
/// <param name="EpisodeCount">Number of live episodes.</param>
/// <param name="StudentCount">Number of accounts that bought the course.</param>
/// <param name="DurationMinutes">Total duration of the live episodes, in whole minutes.</param>
/// <param name="FreeEpisodeCount">Number of live episodes that are free previews.</param>
public sealed record PublicCourseHeaderDto(
    long Id,
    string Name,
    string ShortDescription,
    string? Description,
    string Slug,
    string? ImageUrl,
    decimal? Price,
    decimal? FinalPrice,
    bool IsSaleActive,
    bool IsFeatured,
    bool IsAmazing,
    string? CategoryNames,
    string? InstructorNames,
    int EpisodeCount,
    int StudentCount,
    int DurationMinutes,
    int FreeEpisodeCount);

/// <summary>One downloadable attachment of an episode, as the curriculum lists it (s7.8).</summary>
/// <param name="Id">Attachment identifier; the download endpoint takes it.</param>
/// <param name="FileName">The stored display name of the file.</param>
/// <param name="Size">The file size in bytes.</param>
public sealed record PublicCourseAttachmentDto(long Id, string FileName, long Size);

/// <summary>One episode of the curriculum as the course page shows it.</summary>
/// <param name="Id">Episode identifier.</param>
/// <param name="Title">Episode title.</param>
/// <param name="Description">Optional plain-text description shown under the title, when the course has one.</param>
/// <param name="IsFree">Whether the episode is a free preview.</param>
/// <param name="DurationSeconds">Duration in whole seconds.</param>
/// <param name="HasVideo">Whether a video is attached; the key itself never leaves the server.</param>
/// <param name="WatchState">
/// How far the signed-in account got with this episode, so the curriculum can draw its watched,
/// half-watched and unseen marks (s7.7.4).
/// </param>
/// <param name="Attachments">The live attachments of the episode, in upload order (s7.8).</param>
/// <param name="ExternalVideoUrl">
/// Authorized external video link (e.g. an Aparat video URL) populated only when the viewer is permitted
/// to watch the episode so locked lessons never leak video links to unauthorized callers.
/// </param>
public sealed record PublicCourseEpisodeDto(
    long Id,
    string Title,
    string? Description,
    bool IsFree,
    int DurationSeconds,
    bool HasVideo,
    EpisodeWatchState WatchState = EpisodeWatchState.NotWatched,
    IReadOnlyList<PublicCourseAttachmentDto>? Attachments = null,
    string? ExternalVideoUrl = null);

/// <summary>One section of the curriculum with its live episodes, ordered.</summary>
/// <param name="Id">Section identifier.</param>
/// <param name="Title">Section title.</param>
/// <param name="Episodes">The section's episodes in display order.</param>
public sealed record PublicCourseSectionDto(
    long Id,
    string Title,
    IReadOnlyList<PublicCourseEpisodeDto> Episodes);

/// <summary>The instructor block of the course page.</summary>
/// <param name="Id">Instructor profile identifier.</param>
/// <param name="Name">Full name.</param>
/// <param name="ImageUrl">Public URL of the profile image, or null.</param>
/// <param name="Specialization">Area of expertise, or null.</param>
/// <param name="Bio">Short bio, or null.</param>
/// <param name="Biography">Full biography, or null.</param>
/// <param name="Website">Website link, or null.</param>
/// <param name="Instagram">Instagram link, or null.</param>
/// <param name="LinkedIn">LinkedIn link, or null.</param>
public sealed record PublicCourseInstructorDetailsDto(
    Guid Id,
    string Name,
    string? ImageUrl,
    string? Specialization,
    string? Bio,
    string? Biography,
    string? Website,
    string? Instagram,
    string? LinkedIn);

/// <summary>One active FAQ of the course.</summary>
/// <param name="Title">The question.</param>
/// <param name="Description">The answer.</param>
public sealed record PublicCourseFaqDto(string Title, string Description);

/// <summary>What the signed-in visitor may do on this course page.</summary>
/// <param name="IsSignedIn">Whether the caller has an account.</param>
/// <param name="IsEnrolled">Whether the account bought the course.</param>
/// <param name="IsInWishlist">Whether the course is already on the account's wishlist.</param>
/// <param name="IsStaff">Whether the caller holds the course-management permission.</param>
public sealed record PublicCourseViewerStateDto(
    bool IsSignedIn,
    bool IsEnrolled,
    bool IsInWishlist,
    bool IsStaff);

/// <summary>
/// What is needed to decide whether an account may record playback progress for an episode: the
/// course it belongs to and whether it is a free preview.
/// </summary>
/// <param name="EpisodeId">The episode being checked.</param>
/// <param name="CourseId">The course the episode belongs to.</param>
/// <param name="IsFree">Whether the episode is a free preview.</param>
/// <param name="DurationSeconds">The stored length, used to cap the position and judge completion.</param>
public sealed record PublicEpisodeAccessDto(long EpisodeId, long CourseId, bool IsFree, int DurationSeconds);

/// <summary>Everything the course page renders.</summary>
/// <param name="Course">The header row.</param>
/// <param name="Sections">The curriculum.</param>
/// <param name="Instructors">The instructors of the course.</param>
/// <param name="Faqs">The active course FAQs.</param>
/// <param name="Viewer">What this visitor may do.</param>
/// <param name="ActiveEpisodeId">The episode the player may open, or null when none may be played.</param>
/// <param name="ResumePositionSeconds">
/// Where the viewer stopped watching the active episode, in whole seconds; null when it never started.
/// The player seeks here on load, so a closed tab or a navigation away does not cost the position.
/// </param>
/// <param name="LastWatchedEpisodeId">
/// The episode this account touched most recently, which «ادامه یادگیری» opens (s4.7.3); null when
/// the account has not started the course.
/// </param>
public sealed record PublicCoursePageDto(
    PublicCourseHeaderDto Course,
    IReadOnlyList<PublicCourseSectionDto> Sections,
    IReadOnlyList<PublicCourseInstructorDetailsDto> Instructors,
    IReadOnlyList<PublicCourseFaqDto> Faqs,
    PublicCourseViewerStateDto Viewer,
    long? ActiveEpisodeId,
    int? ResumePositionSeconds = null,
    long? LastWatchedEpisodeId = null);

#endregion

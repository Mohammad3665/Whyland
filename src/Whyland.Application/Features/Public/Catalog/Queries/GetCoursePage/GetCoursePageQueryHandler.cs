using Whyland.Application.Common.Observability;
using Whyland.Domain.Model.Catalog.Course.Repositories;
using Whyland.Shared.Dtos.Catalog.PublicCourse;

namespace Whyland.Application.Features.Public.Catalog.Queries.GetCoursePage;

/// <summary>
/// Handles <see cref="GetCoursePageQuery"/>: resolves the published course, its curriculum, its
/// instructors and its FAQs, decides which episode the visitor may actually play, and reports the
/// wishlist state of a signed-in account.
/// </summary>
/// <remarks>
/// The player is authorized here, on the server, and the page only receives an episode id it may
/// open. A free preview of a published course is open to everyone; every other episode needs a
/// purchase (or staff preview). The media endpoint repeats the same check, so an edited URL still
/// cannot stream anything the caller did not pay for.
/// </remarks>
/// <param name="unitOfWork">Gives access to the public catalog read repositories.</param>
public sealed class GetCoursePageQueryHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<GetCoursePageQuery, PublicCoursePageDto>
{
    /// <summary>Reads the course page.</summary>
    /// <param name="query">The slug, the viewer and the requested episode.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The course page, or a not-found failure when no published course has that slug.</returns>
    public async Task<Result<PublicCoursePageDto>> Handle(
        GetCoursePageQuery query,
        CancellationToken ct)
    {
        var repository = unitOfWork.PublicCourseQueryRepository;

        var slug = (query.Slug ?? string.Empty).Trim().ToLowerInvariant();
        if (slug.Length == 0)
            return CourseErrors.NotFoundBySlug(slug);

        var header = await repository.GetHeaderAsync(slug, ct);
        if (header is null)
            return CourseErrors.NotFoundBySlug(slug);

        var courseId = CourseId.From(header.Id);

        var sections = await repository.GetSectionsAsync(courseId, ct);
        var instructors = await repository.GetInstructorsAsync(courseId, ct);
        var faqs = await repository.GetFaqsAsync(courseId, ct);

        var isEnrolled = false;
        var isInWishlist = false;

        if (query.UserId is { } userId)
        {
            isEnrolled = await repository.IsEnrolledAsync(courseId, userId, ct);
            isInWishlist = await repository.IsInWishlistAsync(courseId, userId, ct);
        }

        var viewer = new PublicCourseViewerStateDto(
            query.UserId is not null, isEnrolled, isInWishlist, query.IsStaff);

        // The account's own playback rows decide the three marks of the curriculum and the episode
        // «ادامه یادگیری» opens (s7.7.4, s4.7.3). An anonymous visitor has none, so every row draws
        // as unseen.
        IReadOnlyDictionary<long, PublicEpisodeProgressDto> progress = query.UserId is { } viewerId
            ? await repository.GetEpisodeProgressAsync(viewerId, courseId, ct)
            : new Dictionary<long, PublicEpisodeProgressDto>();

        if (progress.Count > 0)
        {
            sections =
            [
                .. sections.Select(section => section with
                {
                    Episodes =
                    [
                        .. section.Episodes.Select(episode => episode with
                        {
                            WatchState = progress.TryGetValue(episode.Id, out var row)
                                ? row.IsCompleted
                                    ? EpisodeWatchState.Watched
                                    : row.PositionSeconds > 0
                                        ? EpisodeWatchState.InProgress
                                        : EpisodeWatchState.NotWatched
                                : EpisodeWatchState.NotWatched,
                        }),
                    ],
                }),
            ];
        }

        // The most recently touched episode is where «ادامه یادگیری» resumes, so a closed browser
        // does not send the viewer back to the first lesson.
        var lastWatchedEpisodeId = progress.Values
            .Where(x => x.LastWatchedAt is not null)
            .OrderByDescending(x => x.LastWatchedAt)
            .Select(x => (long?)x.EpisodeId)
            .FirstOrDefault();

        var episodes = sections.SelectMany(x => x.Episodes).ToList();

        // An episode is playable when it has a video and the caller is allowed to watch it: staff,
        // the owner of the course, or anyone for a free preview of a published course.
        bool Playable(PublicCourseEpisodeDto episode) =>
            episode.HasVideo && (query.IsStaff || isEnrolled || episode.IsFree);

        // Strip any external video link (e.g. Aparat URL) from episodes the viewer is not authorized
        // to watch, while preserving it on playable episodes so the course page can embed providers
        // such as Aparat directly.
        sections =
        [
            .. sections.Select(section => section with
            {
                Episodes =
                [
                    .. section.Episodes.Select(episode => episode with
                    {
                        ExternalVideoUrl = Playable(episode) && Episode.IsExternalVideo(episode.ExternalVideoUrl)
                            ? episode.ExternalVideoUrl
                            : null,
                    }),
                ],
            }),
        ];

        long? activeEpisodeId;
        var activeIsFree = false;

        if (query.EpisodeId is { } requested)
        {
            var chosen = episodes.FirstOrDefault(x => x.Id == requested);
            activeEpisodeId = chosen is not null && Playable(chosen) ? chosen.Id : null;
            activeIsFree = chosen?.IsFree ?? false;
        }
        else
        {
            var first = episodes.FirstOrDefault(Playable);
            activeEpisodeId = first?.Id;
            activeIsFree = first?.IsFree ?? false;
        }

        // A saved position exists for every episode the caller may watch: the buyer, the staff preview
        // or a free preview. It is what the player seeks to on load (s4.7.3).
        int? resumePosition = null;

        if (activeEpisodeId is { } activeId
            && query.UserId is { } resumeViewerId
            && (isEnrolled || query.IsStaff || activeIsFree))
        {
            resumePosition = await repository.GetWatchedPositionAsync(resumeViewerId, activeId, ct);
        }

        WhylandTelemetry.CourseViewed();

        return new PublicCoursePageDto(
            header, sections, instructors, faqs, viewer, activeEpisodeId, resumePosition, lastWatchedEpisodeId);
    }
}

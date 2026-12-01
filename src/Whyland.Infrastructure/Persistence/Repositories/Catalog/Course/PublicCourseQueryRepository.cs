using System.Globalization;

using Whyland.Domain.Model.Catalog.Course.Repositories;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Catalog.PublicCourse;
using Whyland.Shared.Enums;
using Whyland.Shared.Filters;

using CategoryEntity = Whyland.Domain.Model.Catalog.Category.Entities.Category;
using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using CourseFaqEntity = Whyland.Domain.Model.Catalog.CourseFaq.Entities.CourseFaq;
using CourseInstructorEntity = Whyland.Domain.Model.Catalog.CourseInstructor.Entities.CourseInstructor;
using CourseSectionEntity = Whyland.Domain.Model.Catalog.CourseSection.Entities.CourseSection;
using EpisodeEntity = Whyland.Domain.Model.Catalog.Episode.Entities.Episode;
using EpisodeAttachmentEntity = Whyland.Domain.Model.Catalog.EpisodeAttachment.Entities.EpisodeAttachment;
using FavoriteCourseEntity = Whyland.Domain.Model.Interactions.FavoriteCourse.Entities.FavoriteCourse;
using InstructorProfileEntity = Whyland.Domain.Model.Identity.InstructorProfile.Entities.InstructorProfile;
using UserCourseEntity = Whyland.Domain.Model.Learning.UserCourse.Entities.UserCourse;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;
using UserEpisodeProgressEntity = Whyland.Domain.Model.Learning.UserEpisodeProgress.Entities.UserEpisodeProgress;

namespace Whyland.Infrastructure.Persistence.Repositories.Catalog.Course;

/// <summary>
/// Dapper-backed read side of the public catalog (s7.2, s13.2).
/// </summary>
/// <remarks>
/// Every statement starts from the published, non-deleted rows and is assembled by the shared query
/// builder. The generic filter names a whitelisted public column - a property of the course, a
/// membership through its categories or instructors, or the free/paid flag - so a browser can never
/// reach an identifier, an audit column or the visibility status. A condition for a name that was
/// never registered is dropped by the engine instead of reaching the SQL.
/// </remarks>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class PublicCourseQueryRepository(NpgsqlDataSource dataSource) : IPublicCourseQueryRepository
{
    private const string catalog = SchemaConstants.Catalog;
    private const string identity = SchemaConstants.Identity;
    private const string interactions = SchemaConstants.Interactions;
    private const string learning = SchemaConstants.Learning;

    /// <summary>Public prefix every stored image path is served under.</summary>
    private const string UploadsRoot = "/uploads/images/";

    /// <summary>Filter key of the category membership; the sidebar and the picker share it.</summary>
    private const string CategoryFilter = "CategoryId";

    /// <summary>Filter key of the instructor membership; the sidebar and the picker share it.</summary>
    private const string InstructorFilter = "InstructorProfileId";

    /// <summary>Filter key of the free/paid flag.</summary>
    private const string FreeFilter = "IsFree";

    /// <summary>Alias the curriculum's episodes are joined under while reading progress.</summary>
    private const string EpisodeAlias = "ep";

    /// <summary>Alias the curriculum's sections are joined under while reading progress.</summary>
    private const string SectionAlias = "sec";

    #region SQL fragments

    /// <summary>The fully qualified course table the builder quotes for itself.</summary>
    private static readonly string CourseTable = $"{catalog}.Courses";

    /// <summary>Instructors of the course under alias <c>t0</c> as one cell.</summary>
    private static readonly string InstructorNameColumn = $"""
        (SELECT string_agg(DISTINCT iu."FirstName" || ' ' || iu."LastName", '، ')
         FROM {catalog}."CourseInstructors" ci
         JOIN {identity}."InstructorProfiles" ip ON ip."Id" = ci."InstructorProfileId"
         JOIN {identity}."Users" iu ON iu."Id" = ip."UserId"
         WHERE ci."CourseId" = t0."Id")
        """;

    /// <summary>Active categories of the course under alias <c>t0</c> as one cell.</summary>
    private static readonly string CategoryNameColumn = $"""
        (SELECT string_agg(DISTINCT cat."Name", '، ')
         FROM {catalog}."CourseCategories" cc
         JOIN {catalog}."Categories" cat ON cat."Id" = cc."CategoryId" AND cat."IsDeleted" = FALSE
         WHERE cc."CourseId" = t0."Id")
        """;

    /// <summary>The public image URL derived from the stored path (or passed through when rooted/absolute).</summary>
    private static readonly string ImageUrlColumn = $"""
        CASE WHEN t0."MainImage" IS NULL OR t0."MainImage" = '' THEN NULL
             WHEN t0."MainImage" LIKE '/%' OR t0."MainImage" LIKE 'http://%' OR t0."MainImage" LIKE 'https://%' THEN t0."MainImage"
             ELSE '{UploadsRoot}' || t0."MainImage" END
        """;

    /// <summary>
    /// The price after the course-level discount, computed exactly like <c>Course.GetEffectivePrice</c>
    /// so the card, the course page and the cart all quote the same number (s7.2.5).
    /// </summary>
    private static readonly string FinalPriceColumn = """
        CASE
            WHEN t0."Price" IS NULL THEN NULL
            WHEN t0."DiscountType" = 1 THEN t0."Price" - (t0."Price" * t0."DiscountValue" / 100)
            WHEN t0."DiscountType" = 2 THEN GREATEST(t0."Price" - t0."DiscountValue", 0)
            ELSE t0."Price" END
        """;

    /// <summary>Live episodes of the course under alias <c>t0</c>.</summary>
    private static readonly string EpisodeCountColumn = $"""
        (SELECT count(*)::int FROM {catalog}."Episodes" e
         JOIN {catalog}."CourseSections" s ON s."Id" = e."SectionId"
         WHERE s."CourseId" = t0."Id" AND e."IsDeleted" = FALSE AND s."IsDeleted" = FALSE)
        """;

    /// <summary>Live episodes of the course under alias <c>t0</c> that are free previews.</summary>
    private static readonly string FreeEpisodeCountColumn = $"""
        (SELECT count(*)::int FROM {catalog}."Episodes" e
         JOIN {catalog}."CourseSections" s ON s."Id" = e."SectionId"
         WHERE s."CourseId" = t0."Id" AND e."IsDeleted" = FALSE AND s."IsDeleted" = FALSE
           AND e."IsFree" = TRUE)
        """;

    /// <summary>Accounts that bought the course under alias <c>t0</c>.</summary>
    private static readonly string StudentCountColumn = $"""
        (SELECT count(*)::int FROM {learning}."UserCourses" uc WHERE uc."CourseId" = t0."Id")
        """;

    /// <summary>Whole minutes of the live episodes of the course under alias <c>t0</c>.</summary>
    private static readonly string DurationMinutesColumn = $"""
        (SELECT (COALESCE(SUM(EXTRACT(EPOCH FROM e."Duration")), 0) / 60)::int
         FROM {catalog}."Episodes" e
         JOIN {catalog}."CourseSections" s ON s."Id" = e."SectionId"
         WHERE s."CourseId" = t0."Id" AND e."IsDeleted" = FALSE AND s."IsDeleted" = FALSE)
        """;

    /// <summary>Published courses a category holds, for the sidebar.</summary>
    private static readonly string CategoryCourseCountColumn = $"""
        (SELECT count(*)::int
         FROM {catalog}."CourseCategories" cc
         JOIN {catalog}."Courses" c ON c."Id" = cc."CourseId"
         WHERE cc."CategoryId" = t0."Id" AND c."IsDeleted" = FALSE AND c."DisplayStatus" = 1)
        """;

    /// <summary>Published courses an instructor teaches, for the sidebar.</summary>
    private static readonly string InstructorCourseCountColumn = $"""
        (SELECT count(*)::int
         FROM {catalog}."CourseInstructors" ci
         JOIN {catalog}."Courses" c ON c."Id" = ci."CourseId"
         WHERE ci."InstructorProfileId" = t0."Id" AND c."IsDeleted" = FALSE AND c."DisplayStatus" = 1)
        """;

    /// <summary>The category membership a filter condition tests.</summary>
    private static readonly string CategoryMembership =
        "(EXISTS (SELECT 1 FROM " + catalog +
        ".\"CourseCategories\" cc WHERE cc.\"CourseId\" = t0.\"Id\" AND cc.\"CategoryId\" = {value}))";

    /// <summary>The instructor membership a filter condition tests.</summary>
    private static readonly string InstructorMembership =
        "(EXISTS (SELECT 1 FROM " + catalog +
        ".\"CourseInstructors\" ci WHERE ci.\"CourseId\" = t0.\"Id\" AND ci.\"InstructorProfileId\" = {value}))";

    /// <summary>The free/paid flag a filter condition tests: a free course stores no price.</summary>
    private const string FreeMembership = "(t0.\"Price\" IS NULL) = {value}";

    #endregion

    #region Listing

    /// <inheritdoc />
    public async Task<PagedResult<PublicCourseCardDto>> GetCatalogAsync(
        PublicCourseCatalogCriteria criteria,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var builder = DapperFluentQueryBuilder<CourseEntity>.Create(CourseTable, x => x.Id)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            // The sort keys the sort box offers; a request can only name one of these.
            .Sortable(x => x.CreatedAt)
            .SortableExpression("COALESCE(t0.\"Price\", 0)", "SortPrice", typeof(decimal))
            .SortableExpression(StudentCountColumn, "Popularity", typeof(int))
            // The public filter keys. Identifiers, slugs, audit columns and the display status stay
            // unregistered, so a hand-written filter naming them matches nothing.
            .Sortable(x => x.Name)
            .Sortable(x => x.ShortDescription)
            .Sortable(x => x.Price)
            .Sortable(x => x.IsFeatured)
            .Sortable(x => x.IsAmazing)
            .Membership(CategoryFilter, CategoryMembership, typeof(long))
            .Membership(InstructorFilter, InstructorMembership, typeof(Guid))
            .Membership(FreeFilter, FreeMembership, typeof(bool));

        if (criteria.CategoryId is { } categoryId)
            builder.WhereColumn(CategoryFilter, FilterOperator.Equals, Text(categoryId));

        if (criteria.InstructorProfileId is { } instructorId)
            builder.WhereColumn(InstructorFilter, FilterOperator.Equals, instructorId.ToString());

        if (string.Equals(criteria.PriceMode, "free", StringComparison.OrdinalIgnoreCase))
            builder.WhereColumn(FreeFilter, FilterOperator.Equals, "true");
        else if (string.Equals(criteria.PriceMode, "paid", StringComparison.OrdinalIgnoreCase))
            builder.WhereColumn(FreeFilter, FilterOperator.Equals, "false");

        builder.Search(criteria.Search, x => x.Name, x => x.ShortDescription);

        foreach (var condition in criteria.Filters ?? [])
        {
            // Selecting a column also registers it with the builder, which would otherwise let a
            // hand-written URL filter on Id or Slug. Only the public set reaches the statement.
            if (!PublicCourseFilterProperties.All.Contains(condition.Property))
                continue;

            builder.WhereColumn(condition.Property, condition.Operator, condition.Value);
        }

        builder
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.ShortDescription)
            .Select(x => x.Slug)
            .SelectExpression(ImageUrlColumn, nameof(PublicCourseCardDto.ImageUrl))
            .SelectExpression(InstructorNameColumn, nameof(PublicCourseCardDto.InstructorNames))
            .SelectExpression(CategoryNameColumn, nameof(PublicCourseCardDto.CategoryNames))
            .Select(x => x.Price)
            .SelectExpression(FinalPriceColumn, nameof(PublicCourseCardDto.FinalPrice))
            .Select(x => x.IsFeatured)
            .Select(x => x.IsAmazing)
            .SelectExpression(EpisodeCountColumn, nameof(PublicCourseCardDto.EpisodeCount))
            .SelectExpression(StudentCountColumn, nameof(PublicCourseCardDto.StudentCount))
            .SelectExpression(DurationMinutesColumn, nameof(PublicCourseCardDto.DurationMinutes))
            .TieBreakBy(x => x.Id);

        var (sortKey, direction) = ResolveSort(criteria.Sort);

        return await builder.GetPagedAsync<PublicCourseCardDto>(
            dataSource,
            new QueryRequest
            {
                Page = criteria.Page < 1 ? 1 : criteria.Page,
                Take = Math.Clamp(criteria.PageSize, 1, 48),
                SortBy = sortKey,
                Sort = direction,
            },
            "CreatedAt",
            ct);
    }

    /// <inheritdoc />
    public async Task<PublicCourseCatalogSidebarDto> GetCatalogSidebarAsync(CancellationToken ct = default)
    {
        var categories = await DapperFluentQueryBuilder<CategoryEntity>.Create(
                $"{catalog}.Categories",
                x => x.Id)
            .Where(x => x.IsActive, true)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.LatinName)
            .SelectExpression(CategoryCourseCountColumn, nameof(PublicCourseCategoryDto.CourseCount))
            .Sortable(x => x.DisplayOrder)
            .Sortable(x => x.Id)
            .OrderBy("DisplayOrder")
            .TieBreakBy(x => x.Id)
            .GetAllAsync<PublicCourseCategoryDto>(dataSource, ct);

        var instructors = await DapperFluentQueryBuilder<InstructorProfileEntity>.Create(
                $"{identity}.InstructorProfiles",
                x => x.Id)
            .ClearSelect()
            .Select(x => x.Id)
            .SelectExpression(
                "(SELECT u.\"FirstName\" || ' ' || u.\"LastName\" FROM " + identity +
                ".\"Users\" u WHERE u.\"Id\" = t0.\"UserId\")",
                nameof(PublicCourseInstructorDto.Name))
            .SelectExpression(InstructorCourseCountColumn, nameof(PublicCourseInstructorDto.CourseCount))
            .Sortable(x => x.Id)
            .OrderBy("Id")
            .GetAllAsync<PublicCourseInstructorDto>(dataSource, ct);

        var counts = await DapperFluentQueryBuilder<CourseEntity>.Create(CourseTable, x => x.Id)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            .ClearSelect()
            .SelectExpression("count(*)::int", nameof(CatalogCounts.Total))
            .SelectExpression("count(*) FILTER (WHERE t0.\"Price\" IS NULL)::int", nameof(CatalogCounts.Free))
            .SelectExpression("count(*) FILTER (WHERE t0.\"Price\" IS NOT NULL)::int", nameof(CatalogCounts.Paid))
            .GetFirstOrDefaultAsync<CatalogCounts>(dataSource, ct);

        return new PublicCourseCatalogSidebarDto(
            [.. categories.Where(x => x.CourseCount > 0)],
            [.. instructors.Where(x => x.CourseCount > 0)],
            counts?.Free ?? 0,
            counts?.Paid ?? 0,
            counts?.Total ?? 0);
    }

    #endregion

    #region Course page

    /// <inheritdoc />
    public Task<PublicCourseHeaderDto?> GetHeaderAsync(string slug, CancellationToken ct = default)
        => DapperFluentQueryBuilder<CourseEntity>.Create(CourseTable, x => x.Id)
            .Where(x => x.Slug, slug)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.ShortDescription)
            .Select(x => x.Description)
            .Select(x => x.Slug)
            .SelectExpression(ImageUrlColumn, nameof(PublicCourseHeaderDto.ImageUrl))
            .Select(x => x.Price)
            .SelectExpression(FinalPriceColumn, nameof(PublicCourseHeaderDto.FinalPrice))
            .Select(x => x.IsSaleActive)
            .Select(x => x.IsFeatured)
            .Select(x => x.IsAmazing)
            .SelectExpression(CategoryNameColumn, nameof(PublicCourseHeaderDto.CategoryNames))
            .SelectExpression(InstructorNameColumn, nameof(PublicCourseHeaderDto.InstructorNames))
            .SelectExpression(EpisodeCountColumn, nameof(PublicCourseHeaderDto.EpisodeCount))
            .SelectExpression(StudentCountColumn, nameof(PublicCourseHeaderDto.StudentCount))
            .SelectExpression(DurationMinutesColumn, nameof(PublicCourseHeaderDto.DurationMinutes))
            .SelectExpression(FreeEpisodeCountColumn, nameof(PublicCourseHeaderDto.FreeEpisodeCount))
            .Limit(1)
            .GetFirstOrDefaultAsync<PublicCourseHeaderDto>(dataSource, ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<PublicCourseSectionDto>> GetSectionsAsync(
        CourseId courseId,
        CancellationToken ct = default)
    {
        var sections = await DapperFluentQueryBuilder<CourseSectionEntity>.Create(
                $"{catalog}.CourseSections",
                x => x.Id)
            .Where(x => x.CourseId, courseId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Title)
            .Sortable(x => x.DisplayOrder)
            .Sortable(x => x.Id)
            .OrderBy("DisplayOrder")
            .TieBreakBy(x => x.Id)
            .GetAllAsync<SectionRow>(dataSource, ct);

        if (sections.Count == 0)
            return [];

        var sectionIds = sections.Select(x => (object?)x.Id).ToList();

        var episodes = await DapperFluentQueryBuilder<EpisodeEntity>.Create(
                $"{catalog}.Episodes",
                x => x.Id)
            .WhereIn(x => x.SectionId, sectionIds)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.SectionId)
            .Select(x => x.Title)
            .Select(x => x.Description)
            .Select(x => x.IsFree)
            .SelectExpression(
                "(COALESCE(EXTRACT(EPOCH FROM t0.\"Duration\"), 0))::int",
                nameof(EpisodeRow.DurationSeconds))
            .SelectExpression(
                "(t0.\"Video\" IS NOT NULL AND t0.\"Video\" <> '')",
                nameof(EpisodeRow.HasVideo))
            .Select(x => x.Video, nameof(EpisodeRow.ExternalVideoUrl))
            .Sortable(x => x.DisplayOrder)
            .Sortable(x => x.Id)
            .OrderBy("DisplayOrder")
            .TieBreakBy(x => x.Id)
            .GetAllAsync<EpisodeRow>(dataSource, ct);

        // The attachments of the whole course are read in one statement and grouped, so the
        // curriculum lists every file under its own episode without a query per row (s7.8).
        var episodeIds = episodes.Select(x => (object?)x.Id).ToList();

        var attachments = episodeIds.Count == 0
            ? []
            : await DapperFluentQueryBuilder<EpisodeAttachmentEntity>.Create(
                    $"{catalog}.EpisodeAttachments",
                    x => x.EpisodeId)
                .WhereIn(x => x.EpisodeId, episodeIds)
                .Where(x => x.IsDeleted, false)
                .ClearSelect()
                .Select(x => x.Id)
                .Select(x => x.EpisodeId)
                .Select(x => x.FileName)
                .Select(x => x.Size)
                .Sortable(x => x.CreatedAt)
                .OrderBy("CreatedAt")
                .GetAllAsync<AttachmentRow>(dataSource, ct);

        var bySection = episodes.ToLookup(x => x.SectionId);
        var attachmentsByEpisode = attachments.ToLookup(x => x.EpisodeId);

        return
        [
            .. sections.Select(section => new PublicCourseSectionDto(
                section.Id,
                section.Title,
                [.. bySection[section.Id].Select(episode => new PublicCourseEpisodeDto(
                    episode.Id,
                    episode.Title,
                    episode.Description,
                    episode.IsFree,
                    episode.DurationSeconds,
                    episode.HasVideo,
                    Attachments:
                    [
                        .. attachmentsByEpisode[episode.Id].Select(attachment =>
                            new PublicCourseAttachmentDto(attachment.Id, attachment.FileName, attachment.Size)),
                    ],
                    ExternalVideoUrl: episode.ExternalVideoUrl))])),
        ];
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PublicCourseInstructorDetailsDto>> GetInstructorsAsync(
        CourseId courseId,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<InstructorProfileEntity>.Create(
                $"{identity}.InstructorProfiles",
                x => x.Id)
            .Join<CourseInstructorEntity>(
                $"{catalog}.CourseInstructors",
                p => p.Id,
                ci => ci.InstructorProfileId)
            .WhereFrom<CourseInstructorEntity>(ci => ci.CourseId, courseId.Value)
            .ClearSelect()
            .Select(x => x.Id)
            .SelectExpression(
                "(SELECT u.\"FirstName\" || ' ' || u.\"LastName\" FROM " + identity +
                ".\"Users\" u WHERE u.\"Id\" = t0.\"UserId\")",
                nameof(PublicCourseInstructorDetailsDto.Name))
            .SelectExpression(
                $"CASE WHEN t0.\"ProfileImage\" IS NULL OR t0.\"ProfileImage\" = '' THEN NULL " +
                $"WHEN t0.\"ProfileImage\" LIKE '/%' OR t0.\"ProfileImage\" LIKE 'http://%' OR t0.\"ProfileImage\" LIKE 'https://%' THEN t0.\"ProfileImage\" " +
                $"ELSE '{UploadsRoot}' || t0.\"ProfileImage\" END",
                nameof(PublicCourseInstructorDetailsDto.ImageUrl))
            .Select(x => x.Specialization)
            .Select(x => x.Bio)
            .Select(x => x.Biography)
            .Select(x => x.Website)
            .Select(x => x.Instagram)
            .Select(x => x.LinkedIn)
            .Sortable(x => x.Id)
            .OrderBy("Id")
            .GetAllAsync<PublicCourseInstructorDetailsDto>(dataSource, ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<PublicCourseFaqDto>> GetFaqsAsync(
        CourseId courseId,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<CourseFaqEntity>.Create(
                $"{catalog}.CourseFaqs",
                x => x.Id)
            .Where(x => x.CourseId, courseId.Value)
            .Where(x => x.IsActive, true)
            .ClearSelect()
            .Select(x => x.Title)
            .Select(x => x.Description)
            .Sortable(x => x.DisplayOrder)
            .Sortable(x => x.Id)
            .OrderBy("DisplayOrder")
            .TieBreakBy(x => x.Id)
            .GetAllAsync<PublicCourseFaqDto>(dataSource, ct);

    /// <inheritdoc />
    public async Task<bool> ExistsPublishedAsync(CourseId courseId, CancellationToken ct = default)
    {
        var row = await DapperFluentQueryBuilder<CourseEntity>.Create(CourseTable, x => x.Id)
            .Where(x => x.Id, courseId.Value)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            .ClearSelect()
            .Select(x => x.Id)
            .Limit(1)
            .GetFirstOrDefaultAsync<IdRow>(dataSource, ct);

        return row is not null;
    }

    /// <inheritdoc />
    public async Task<bool> IsEnrolledAsync(
        CourseId courseId,
        UserId userId,
        CancellationToken ct = default)
    {
        var row = await DapperFluentQueryBuilder<UserCourseEntity>.Create(
                $"{learning}.UserCourses",
                x => x.UserId)
            .Where(x => x.UserId, userId.Value)
            .Where(x => x.CourseId, courseId.Value)
            .ClearSelect()
            .Select(x => x.CourseId)
            .Limit(1)
            .GetFirstOrDefaultAsync<CourseRow>(dataSource, ct);

        return row is not null;
    }

    /// <inheritdoc />
    public async Task<bool> IsInWishlistAsync(
        CourseId courseId,
        UserId userId,
        CancellationToken ct = default)
    {
        var row = await DapperFluentQueryBuilder<FavoriteCourseEntity>.Create(
                $"{interactions}.FavoriteCourses",
                x => x.UserId)
            .Where(x => x.UserId, userId.Value)
            .Where(x => x.CourseId, courseId.Value)
            .ClearSelect()
            .Select(x => x.CourseId)
            .Limit(1)
            .GetFirstOrDefaultAsync<CourseRow>(dataSource, ct);

        return row is not null;
    }

    /// <inheritdoc />
    public async Task<PublicEpisodeAccessDto?> GetEpisodeAccessAsync(
        long episodeId,
        CancellationToken ct = default)
    {
        var episode = await DapperFluentQueryBuilder<EpisodeEntity>.Create(
                $"{catalog}.Episodes",
                x => x.Id)
            .Where(x => x.Id, episodeId)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.SectionId)
            .Select(x => x.IsFree)
            .SelectExpression(
                "(COALESCE(EXTRACT(EPOCH FROM t0.\"Duration\"), 0))::int",
                nameof(EpisodeAccessRow.DurationSeconds))
            .Limit(1)
            .GetFirstOrDefaultAsync<EpisodeAccessRow>(dataSource, ct);

        if (episode is null)
            return null;

        var section = await DapperFluentQueryBuilder<CourseSectionEntity>.Create(
                $"{catalog}.CourseSections",
                x => x.Id)
            .Where(x => x.Id, episode.SectionId)
            .ClearSelect()
            .Select(x => x.CourseId)
            .Limit(1)
            .GetFirstOrDefaultAsync<CourseSectionRow>(dataSource, ct);

        return section is null
            ? null
            : new PublicEpisodeAccessDto(episode.Id, section.CourseId, episode.IsFree, episode.DurationSeconds);
    }

    /// <inheritdoc />
    public async Task<int?> GetWatchedPositionAsync(
        UserId userId,
        long episodeId,
        CancellationToken ct = default)
    {
        var row = await DapperFluentQueryBuilder<UserEpisodeProgressEntity>.Create(
                $"{learning}.UserEpisodeProgresses",
                x => x.EpisodeId)
            .Where(x => x.UserId, userId.Value)
            .Where(x => x.EpisodeId, episodeId)
            .ClearSelect()
            // The column is a PostgreSQL interval; EPOCH turns it back into the seconds the player sent.
            .SelectExpression(
                "(COALESCE(EXTRACT(EPOCH FROM t0.\"LastWatchedPosition\"), 0))::int",
                nameof(PositionRow.PositionSeconds))
            .Limit(1)
            .GetFirstOrDefaultAsync<PositionRow>(dataSource, ct);

        return row is null || row.PositionSeconds <= 0 ? null : row.PositionSeconds;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<long, PublicEpisodeProgressDto>> GetEpisodeProgressAsync(
        UserId userId,
        CourseId courseId,
        CancellationToken ct = default)
    {
        var rows = await DapperFluentQueryBuilder<UserEpisodeProgressEntity>.Create(
                $"{learning}.UserEpisodeProgresses",
                x => x.UserId)
            .Join<EpisodeEntity>(
                $"{catalog}.Episodes",
                progress => progress.EpisodeId,
                episode => episode.Id,
                EpisodeAlias)
            .Builder
            .Join<EpisodeEntity, CourseSectionEntity>(
                $"{catalog}.CourseSections",
                episode => episode.SectionId,
                section => section.Id,
                SectionAlias)
            .Builder
            .Where(x => x.UserId, userId.Value)
            .WhereFrom<CourseSectionEntity>(section => section.CourseId, courseId.Value)
            .WhereFrom<EpisodeEntity>(episode => episode.IsDeleted, false)
            .ClearSelect()
            .Select(x => x.EpisodeId)
            // A finished row carries a completion stamp; a position within three seconds of the end
            // also counts, which is how a viewing recorded before the threshold existed still draws
            // as watched in the curriculum (s7.7.4.1).
            .SelectExpression(
                "(t0.\"CompletedAt\" IS NOT NULL OR (COALESCE(EXTRACT(EPOCH FROM ep.\"Duration\"), 0) > 0 " +
                "AND COALESCE(EXTRACT(EPOCH FROM t0.\"LastWatchedPosition\"), 0) " +
                ">= COALESCE(EXTRACT(EPOCH FROM ep.\"Duration\"), 0) - 3))",
                nameof(ProgressRow.IsCompleted))
            // The column is a PostgreSQL interval; EPOCH turns it back into the seconds the player sent.
            .SelectExpression(
                "(COALESCE(EXTRACT(EPOCH FROM t0.\"LastWatchedPosition\"), 0))::int",
                nameof(ProgressRow.PositionSeconds))
            .Select(x => x.LastWatchedAt)
            .GetAllAsync<ProgressRow>(dataSource, ct);

        return rows.ToDictionary(
            row => row.EpisodeId,
            row => new PublicEpisodeProgressDto(
                row.EpisodeId,
                row.IsCompleted,
                row.PositionSeconds,
                row.LastWatchedAt));
    }

    #endregion

    /// <summary>Maps a sort token onto the registered column and direction it means.</summary>
    /// <param name="sort">The token the application layer normalized.</param>
    private static (string Key, SortType Direction) ResolveSort(string? sort) =>
        (sort ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "oldest" => ("CreatedAt", SortType.Asc),
            "cheapest" => ("SortPrice", SortType.Asc),
            "expensive" => ("SortPrice", SortType.Desc),
            "popular" => ("Popularity", SortType.Desc),
            _ => ("CreatedAt", SortType.Desc),
        };

    /// <summary>Formats a number for a condition value without depending on the host culture.</summary>
    /// <param name="value">The number.</param>
    private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>One section header read before its episodes.</summary>
    /// <param name="Id">Section identifier.</param>
    /// <param name="Title">Section title.</param>
    private sealed record SectionRow(long Id, string Title);

    /// <summary>One episode row of the curriculum read.</summary>
    /// <param name="Id">Episode identifier.</param>
    /// <param name="SectionId">Owning section.</param>
    /// <param name="Title">Episode title.</param>
    /// <param name="Description">Optional description of what the episode covers.</param>
    /// <param name="IsFree">Whether it is a free preview.</param>
    /// <param name="DurationSeconds">Duration in whole seconds.</param>
    /// <param name="HasVideo">Whether a video is attached.</param>
    /// <param name="ExternalVideoUrl">Raw stored video path/link used internally before authorization filtering.</param>
    private sealed record EpisodeRow(
        long Id,
        long SectionId,
        string Title,
        string? Description,
        bool IsFree,
        int DurationSeconds,
        bool HasVideo,
        string? ExternalVideoUrl);

    /// <summary>A row that only proves its row exists; <c>Id</c> matches <c>Select(x =&gt; x.Id)</c>.</summary>
    /// <param name="Id">The matched key.</param>
    private sealed record IdRow(long Id);

    /// <summary>A row that only proves its row exists; <c>CourseId</c> matches the membership selects.</summary>
    /// <param name="CourseId">The matched course.</param>
    private sealed record CourseRow(long CourseId);

    /// <summary>The section, access flag, and duration of one episode.</summary>
    /// <param name="Id">Episode identifier.</param>
    /// <param name="SectionId">Owning section.</param>
    /// <param name="IsFree">Whether it is a free preview.</param>
    /// <param name="DurationSeconds">The episode length in whole seconds, or zero when unset.</param>
    private sealed record EpisodeAccessRow(long Id, long SectionId, bool IsFree, int DurationSeconds);

    /// <summary>One live attachment of an episode, as the curriculum lists it.</summary>
    /// <param name="Id">Attachment identifier.</param>
    /// <param name="EpisodeId">The episode it belongs to.</param>
    /// <param name="FileName">The stored display name.</param>
    /// <param name="Size">The file size in bytes.</param>
    private sealed record AttachmentRow(long Id, long EpisodeId, string FileName, long Size);

    /// <summary>One playback row of an account on an episode of the course.</summary>
    /// <param name="EpisodeId">The watched episode.</param>
    /// <param name="IsCompleted">Whether the completion threshold was passed.</param>
    /// <param name="PositionSeconds">The last stored position in whole seconds.</param>
    /// <param name="LastWatchedAt">The last reported playback time.</param>
    private sealed record ProgressRow(
        long EpisodeId,
        bool IsCompleted,
        int PositionSeconds,
        DateTime? LastWatchedAt);

    /// <summary>The course of one section.</summary>
    /// <param name="CourseId">Owning course.</param>
    private sealed record CourseSectionRow(long CourseId);

    /// <summary>Where an account stopped watching an episode.</summary>
    /// <param name="PositionSeconds">The stored playback position in whole seconds.</param>
    private sealed record PositionRow(int PositionSeconds);

    /// <summary>The published, free and paid totals of the catalog.</summary>
    /// <param name="Total">All published courses.</param>
    /// <param name="Free">Published courses without a price.</param>
    /// <param name="Paid">Published courses with a price.</param>
    private sealed record CatalogCounts(int Total, int Free, int Paid);
}

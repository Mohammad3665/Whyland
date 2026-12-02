using Whyland.Application.Features.Admin.BlogPosts;
using Whyland.Application.Features.Admin.Courses;
using Whyland.Domain.Model.Content.Search.Repositories;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Public.Search;
using Whyland.Shared.Text;

using BlogCategoryEntity = Whyland.Domain.Model.Blog.BlogCategory.Entities.BlogCategory;
using BlogPostEntity = Whyland.Domain.Model.Blog.BlogPost.Entities.BlogPost;
using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;

namespace Whyland.Infrastructure.Persistence.Repositories.Content;

/// <summary>
/// Dapper-backed read repository delivering fast autocomplete suggestions over published courses
/// and published blog articles using <see cref="DapperFluentQueryBuilder{TEntity}"/> and
/// <see cref="DapperSqlBatch"/>.
/// </summary>
/// <remarks>
/// Normalizes Persian, Arabic, and ASCII digits across both database expressions and user search
/// keywords so queries such as «پایتون 3» and «پایتون ۳» match seamlessly. Strictly restricts rows
/// to <see cref="DisplayStatus.Published"/> and relies on the builder's soft-delete filter.
/// </remarks>
/// <param name="dataSource">Pooled <see cref="NpgsqlDataSource"/> used to execute batched queries.</param>
public sealed class PublicSearchQueryRepository(NpgsqlDataSource dataSource) : IPublicSearchQueryRepository
{
    #region Constants

    /// <summary>Database schema name owning blog tables.</summary>
    private const string BlogSchema = SchemaConstants.Blog;

    /// <summary>Database schema name owning catalog tables.</summary>
    private const string CatalogSchema = SchemaConstants.Catalog;

    /// <summary>Database schema name owning identity tables.</summary>
    private const string IdentitySchema = SchemaConstants.Identity;

    /// <summary>Eastern Persian and Arabic numerals translated before case-insensitive <c>ILIKE</c> checks.</summary>
    private const string EasternDigits = "۰۱۲۳۴۵۶۷۸۹٠١٢٣٤٥٦٧٨٩";

    /// <summary>Canonical ASCII digits paired positionally with <see cref="EasternDigits"/>.</summary>
    private const string LatinDigits = "01234567890123456789";

    /// <summary>SQL alias assigned to joined blog categories.</summary>
    private const string BlogCategoryAlias = "bc";

    /// <summary>Subquery projecting active categories assigned to the root course row.</summary>
    private static readonly string CourseCategoryNamesExpression = $"""
        COALESCE(
            (SELECT string_agg(DISTINCT cat."Name", '، ')
             FROM {CatalogSchema}."CourseCategories" cc
             JOIN {CatalogSchema}."Categories" cat
               ON cat."Id" = cc."CategoryId" AND cat."IsDeleted" = FALSE
             WHERE cc."CourseId" = {DapperFluentQueryBuilder<CourseEntity>.RootAlias}."Id"),
            '')
        """;

    /// <summary>Subquery projecting instructors teaching the root course row.</summary>
    private static readonly string CourseInstructorNamesExpression = $"""
        COALESCE(
            (SELECT string_agg(DISTINCT iu."FirstName" || ' ' || iu."LastName", '، ')
             FROM {CatalogSchema}."CourseInstructors" ci
             JOIN {IdentitySchema}."InstructorProfiles" ip ON ip."Id" = ci."InstructorProfileId"
             JOIN {IdentitySchema}."Users" iu ON iu."Id" = ip."UserId"
             WHERE ci."CourseId" = {DapperFluentQueryBuilder<CourseEntity>.RootAlias}."Id"),
            '')
        """;

    /// <summary>SQL expression evaluating the post-discount effective course price matching <c>Course.GetEffectivePrice</c>.</summary>
    private static readonly string CourseEffectivePriceExpression = $"""
        CASE
            WHEN {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Price))} IS NULL THEN NULL
            WHEN {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.DiscountType))} = 1
                THEN {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Price))} - ({DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Price))} * {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.DiscountValue))} / 100)
            WHEN {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.DiscountType))} = 2
                THEN GREATEST({DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Price))} - {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.DiscountValue))}, 0)
            ELSE {DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Price))}
        END
        """;

    /// <summary>Fallback-safe category name projection for left-joined blog categories.</summary>
    private static readonly string BlogCategoryNameExpression =
        $"COALESCE(\"{BlogCategoryAlias}\".\"{nameof(BlogCategoryEntity.Name)}\", '')";

    #endregion

    #region Queries

    /// <summary>
    /// Searches published courses and/or published blog articles matching <paramref name="query"/>
    /// inside a single batched database round-trip.
    /// </summary>
    /// <remarks>
    /// Dispatches only the query builders required for <paramref name="scope"/> so single-page
    /// catalog or blog lookups avoid querying unrelated tables.
    /// </remarks>
    /// <param name="query">Trimmed keyword entered by the visitor.</param>
    /// <param name="scope">Normalized scope key from <see cref="PublicSearchScopes"/>.</param>
    /// <param name="limitPerType">Maximum number of rows retrieved per entity category.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Matching published course and article suggestions.</returns>
    public async Task<PublicSearchResultDto> SearchAsync(
        string query,
        string scope,
        int limitPerType,
        CancellationToken ct = default)
    {
        var trimmed = (query ?? string.Empty).Trim();
        if (trimmed.Length == 0)
            return new PublicSearchResultDto(trimmed, [], []);

        var normalizedSearch = Digits.ToLatin(trimmed);
        var includeCourses = scope is PublicSearchScopes.All or PublicSearchScopes.Courses;
        var includeBlogs = scope is PublicSearchScopes.All or PublicSearchScopes.Blogs;

        var builders = new List<IDapperFluentQueryBuilder>(2);

        if (includeCourses)
            builders.Add(BuildCoursesBuilder(normalizedSearch, limitPerType));

        if (includeBlogs)
            builders.Add(BuildBlogsBuilder(normalizedSearch, limitPerType));

        if (builders.Count == 0)
            return new PublicSearchResultDto(trimmed, [], []);

        return await DapperSqlBatch.RunAsync(
            dataSource,
            multi =>
            {
                IReadOnlyList<PublicSearchCourseItemDto> courses = includeCourses
                    ? multi.Read<CourseSearchRow>()
                        .Select(MapCourseItem)
                        .ToList()
                    : [];

                IReadOnlyList<PublicSearchBlogItemDto> blogPosts = includeBlogs
                    ? multi.Read<BlogSearchRow>()
                        .Select(MapBlogItem)
                        .ToList()
                    : [];

                return new PublicSearchResultDto(trimmed, courses, blogPosts);
            },
            ct,
            [.. builders]);
    }

    #endregion

    #region Query builders and mappers

    /// <summary>
    /// Builds the fluent query matching published courses across title, Latin title, slug, and short description.
    /// </summary>
    /// <remarks>
    /// Leaves out heavy curriculum joins and body text so autocomplete keystrokes complete in minimal time.
    /// </remarks>
    /// <param name="normalizedSearch">Trimmed keyword with numerals converted to Latin ASCII digits.</param>
    /// <param name="limit">Maximum course rows to return.</param>
    /// <returns>Configured <see cref="IDapperFluentQueryBuilder"/> instance ready for batch execution.</returns>
    private static IDapperFluentQueryBuilder BuildCoursesBuilder(string normalizedSearch, int limit)
    {
        return DapperFluentQueryBuilder<CourseEntity>.Create($"{CatalogSchema}.Courses", x => x.Id)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Name)
            .Select(x => x.Slug)
            .Select(x => x.MainImage)
            .SelectExpression(CourseCategoryNamesExpression, nameof(CourseSearchRow.CategoryNames))
            .SelectExpression(CourseInstructorNamesExpression, nameof(CourseSearchRow.InstructorNames))
            .SelectExpression(CourseEffectivePriceExpression, nameof(CourseSearchRow.EffectivePrice))
            .SortableExpression(NormalizedColumnExpression(DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Name))), "NormalizedCourseName")
            .SortableExpression(NormalizedColumnExpression(DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.LatinName))), "NormalizedCourseLatinName")
            .SortableExpression(NormalizedColumnExpression(DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.Slug))), "NormalizedCourseSlug")
            .SortableExpression(NormalizedColumnExpression(DapperFluentQueryBuilder<CourseEntity>.RootColumn(nameof(CourseEntity.ShortDescription))), "NormalizedCourseShortDesc")
            .SearchColumns(
                normalizedSearch,
                "NormalizedCourseName",
                "NormalizedCourseLatinName",
                "NormalizedCourseSlug",
                "NormalizedCourseShortDesc")
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);
    }

    /// <summary>
    /// Builds the fluent query matching published blog articles across title, slug, short description, and category name.
    /// </summary>
    /// <remarks>
    /// Deliberately excludes full HTML post content from autocomplete scans to prevent full-text latency spikes.
    /// </remarks>
    /// <param name="normalizedSearch">Trimmed keyword with numerals converted to Latin ASCII digits.</param>
    /// <param name="limit">Maximum blog article rows to return.</param>
    /// <returns>Configured <see cref="IDapperFluentQueryBuilder"/> instance ready for batch execution.</returns>
    private static IDapperFluentQueryBuilder BuildBlogsBuilder(string normalizedSearch, int limit)
    {
        return DapperFluentQueryBuilder<BlogPostEntity>.Create($"{BlogSchema}.BlogPosts", x => x.Id)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            .LeftJoin<BlogCategoryEntity>($"{BlogSchema}.BlogCategories", p => p.CategoryId, c => c.Id, BlogCategoryAlias)
            .Builder
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Title)
            .Select(x => x.Slug)
            .Select(x => x.Image)
            .Select(x => x.CreatedAt)
            .SelectExpression(BlogCategoryNameExpression, nameof(BlogSearchRow.CategoryName))
            .SortableExpression(NormalizedColumnExpression(DapperFluentQueryBuilder<BlogPostEntity>.RootColumn(nameof(BlogPostEntity.Title))), "NormalizedBlogTitle")
            .SortableExpression(NormalizedColumnExpression(DapperFluentQueryBuilder<BlogPostEntity>.RootColumn(nameof(BlogPostEntity.Slug))), "NormalizedBlogSlug")
            .SortableExpression(NormalizedColumnExpression(DapperFluentQueryBuilder<BlogPostEntity>.RootColumn(nameof(BlogPostEntity.ShortDescription))), "NormalizedBlogShortDesc")
            .SortableExpression(NormalizedColumnExpression(BlogCategoryNameExpression), "NormalizedBlogCategory")
            .SearchColumns(
                normalizedSearch,
                "NormalizedBlogTitle",
                "NormalizedBlogSlug",
                "NormalizedBlogShortDesc",
                "NormalizedBlogCategory")
            .OrderBy(x => x.CreatedAt, descending: true)
            .TieBreakBy(x => x.Id)
            .Limit(limit);
    }

    /// <summary>
    /// Wraps a column SQL expression with <c>TRANSLATE</c> to align Persian/Arabic digits with ASCII numerals.
    /// </summary>
    /// <param name="sqlColumnExpression">Quoted root or joined column expression.</param>
    /// <returns>Null-safe SQL text expression with normalized digits.</returns>
    private static string NormalizedColumnExpression(string sqlColumnExpression)
        => $"TRANSLATE(COALESCE({sqlColumnExpression}, ''), '{EasternDigits}', '{LatinDigits}')";

    /// <summary>
    /// Maps a raw course row into its lightweight autocomplete DTO with resolved thumbnail URL.
    /// </summary>
    /// <param name="row">Database projection row produced by <see cref="BuildCoursesBuilder"/>.</param>
    /// <returns>Course suggestion DTO prepared for presentation-layer formatting.</returns>
    private static PublicSearchCourseItemDto MapCourseItem(CourseSearchRow row)
        => new(
            row.Id,
            row.Name,
            row.Slug,
            CourseImageStore.ToThumbnailUrl(row.MainImage),
            CleanNullableText(row.CategoryNames),
            CleanNullableText(row.InstructorNames),
            row.EffectivePrice);

    /// <summary>
    /// Maps a raw blog row into its lightweight autocomplete DTO with resolved thumbnail URL.
    /// </summary>
    /// <param name="row">Database projection row produced by <see cref="BuildBlogsBuilder"/>.</param>
    /// <returns>Blog suggestion DTO prepared for presentation-layer formatting.</returns>
    private static PublicSearchBlogItemDto MapBlogItem(BlogSearchRow row)
        => new(
            row.Id,
            row.Title,
            row.Slug,
            BlogPostImageStore.ToThumbnailUrl(row.Image),
            row.CategoryName?.Trim() ?? string.Empty,
            row.CreatedAt);

    /// <summary>
    /// Trims optional text and collapses blank values to <see langword="null"/>.
    /// </summary>
    /// <param name="value">Optional SQL string projection.</param>
    /// <returns>Trimmed string or <see langword="null"/> when whitespace.</returns>
    private static string? CleanNullableText(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    #endregion

    #region Internal projection rows

    /// <summary>Lightweight course projection row returned by the batched Dapper search.</summary>
    /// <param name="Id">Unique course identifier.</param>
    /// <param name="Name">Persian course title.</param>
    /// <param name="Slug">Course URL slug.</param>
    /// <param name="MainImage">Stored relative or rooted cover path.</param>
    /// <param name="CategoryNames">Comma-separated published category names.</param>
    /// <param name="InstructorNames">Comma-separated instructor display names.</param>
    /// <param name="EffectivePrice">Discounted payable amount in Toman, or <see langword="null"/> when free.</param>
    private sealed record CourseSearchRow(
        long Id,
        string Name,
        string Slug,
        string? MainImage,
        string? CategoryNames,
        string? InstructorNames,
        decimal? EffectivePrice);

    /// <summary>Lightweight blog article projection row returned by the batched Dapper search.</summary>
    /// <param name="Id">Unique article identifier.</param>
    /// <param name="Title">Article headline.</param>
    /// <param name="Slug">Article URL slug.</param>
    /// <param name="Image">Stored relative or rooted thumbnail path.</param>
    /// <param name="CreatedAt">UTC creation timestamp.</param>
    /// <param name="CategoryName">Joined blog category name, or empty when unassigned.</param>
    private sealed record BlogSearchRow(
        long Id,
        string Title,
        string Slug,
        string? Image,
        DateTime CreatedAt,
        string CategoryName);

    #endregion
}

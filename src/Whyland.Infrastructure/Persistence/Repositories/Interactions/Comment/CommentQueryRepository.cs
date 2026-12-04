using Npgsql;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Domain.Model.Interactions.Comment.Repositories;
using Whyland.Infrastructure.Persistence.Extensions;
using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Interactions.Comment;
using Whyland.Shared.Enums;
using Whyland.Shared.Filters;

using BlogPostEntity = Whyland.Domain.Model.Blog.BlogPost.Entities.BlogPost;
using CommentEntity = Whyland.Domain.Model.Interactions.Comment.Entities.Comment;
using CourseEntity = Whyland.Domain.Model.Catalog.Course.Entities.Course;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Infrastructure.Persistence.Repositories.Interactions.Comment;

/// <summary>Dapper reads for comments: the thread under a course, the admin table and one row in full.</summary>
/// <param name="dataSource">The pooled PostgreSQL data source.</param>
public class CommentQueryRepository(NpgsqlDataSource dataSource) : ICommentQueryRepository
{
    #region Fields
    private const string interactions = SchemaConstants.Interactions;
    private const string catalog = SchemaConstants.Catalog;
    private const string blog = SchemaConstants.Blog;
    private const string identity = SchemaConstants.Identity;
    #endregion

    /// <summary>The joined row shape every read here starts from.</summary>
    private static readonly string From = $"""
        {interactions}."Comments" c
        JOIN {identity}."Users" u ON u."Id" = c."AuthorId"
        LEFT JOIN {catalog}."Courses" co ON co."Id" = c."CourseId"
        LEFT JOIN {blog}."BlogPosts" bp ON bp."Id" = c."BlogPostId"
        {SqlDataTableSpec.AuthorJoin("c", SqlDataTableSpec.CreatedByAlias, "CreatedBy")}
        {SqlDataTableSpec.AuthorJoin("c", SqlDataTableSpec.UpdatedByAlias, "UpdatedBy")}
        {SqlDataTableSpec.AuthorJoin("c", "du", "DeletedBy")}
        """;

    private const string CourseNameColumn = """co."Name" """;
    private const string CourseSlugColumn = """co."Slug" """;
    private const string BlogPostTitleColumn = """bp."Title" """;
    private const string BlogPostSlugColumn = """bp."Slug" """;
    private const string AuthorNameColumn = """u."FirstName" || ' ' || u."LastName" """;
    private const string DeletedByNameColumn = """du."FirstName" || ' ' || du."LastName" """;
    private const string TargetTypeColumn = """CASE WHEN c."CourseId" IS NOT NULL THEN 'Course' ELSE 'Blog' END""";
    #region Helpers
    private const string TargetTitleColumn = """COALESCE(co."Name", bp."Title")""";

    private static readonly IReadOnlyDictionary<string, SqlColumn> Columns = SqlDataTableSpec.WithExtras(
        SqlDataTableSpec.ColumnsOf<CommentEntity>("c"),
        [
            ("CourseName", CourseNameColumn, typeof(string)),
            ("CourseSlug", CourseSlugColumn, typeof(string)),
            ("BlogPostTitle", BlogPostTitleColumn, typeof(string)),
            ("BlogPostSlug", BlogPostSlugColumn, typeof(string)),
            ("TargetType", TargetTypeColumn, typeof(string)),
            ("TargetTitle", TargetTitleColumn, typeof(string)),
            ("AuthorName", AuthorNameColumn, typeof(string)),
            .. SqlDataTableSpec.AuthorNames(),
            ("DeletedByName", DeletedByNameColumn, typeof(string)),
        ]);

    private static readonly string[] SearchColumns =
    [
        nameof(CommentEntity.Body),
        "AuthorName",
        "CourseName",
        "BlogPostTitle",
    ];

    private static readonly SqlDataTableSpec TableSpec = new(
        from: From,
        baseWhere: """c."IsDeleted" = FALSE""",
        defaultOrder: """c."CreatedAt" DESC, c."Id" DESC""",
        columns: Columns,
        searchColumns: SearchColumns);

    private static readonly SqlDataTableSpec TrashSpec = new(
        from: From,
        baseWhere: """c."IsDeleted" = TRUE""",
        defaultOrder: """c."DeletedAt" DESC, c."Id" DESC""",
        columns: Columns,
        searchColumns: SearchColumns);

    /// <inheritdoc />
    public Task<IReadOnlyList<PublicCommentDto>> GetForCourseAsync(
        long courseId,
        CancellationToken ct = default) =>
        GetThreadAsync(builder => builder.Where(x => x.CourseId, courseId), ct);

    /// <inheritdoc />
    public Task<IReadOnlyList<PublicCommentDto>> GetForBlogPostAsync(
        long blogPostId,
        CancellationToken ct = default) =>
        GetThreadAsync(builder => builder.Where(x => x.BlogPostId, blogPostId), ct);

    /// <summary>Executes the shared public comment-thread query filtered to one target entity.</summary>
    /// <param name="applyTargetFilter">The apply target filter.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The visible comments of one thread.</returns>
    private Task<IReadOnlyList<PublicCommentDto>> GetThreadAsync(
        Action<DapperFluentQueryBuilder<CommentEntity>> applyTargetFilter,
        CancellationToken ct)
    {
        var parentReplyAuthorSubquery = $"""
            (SELECT ru."FirstName" || ' ' || ru."LastName"
             FROM {identity}."Users" ru
             JOIN {interactions}."Comments" rpc ON rpc."AuthorId" = ru."Id"
             WHERE rpc."Id" = {DapperFluentQueryBuilder<CommentEntity>.RootAlias}."ParentId")
            """;

        var builder = DapperFluentQueryBuilder<CommentEntity>.Create($"{interactions}.Comments", x => x.Id)
            .Join<UserEntity>($"{identity}.Users", x => x.AuthorId, u => u.Id, "u")
            .Builder
            .LeftJoin<UserProfileEntity>($"{identity}.UserProfiles", x => x.AuthorId, up => up.UserId, "up")
            .Builder
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.ParentId)
            .Select(x => x.Body)
            .Select(x => x.AuthorId)
            .SelectExpression("u.\"FirstName\" || ' ' || u.\"LastName\"", nameof(PublicCommentDto.AuthorName))
            .SelectExpression("up.\"Avatar\"", nameof(PublicCommentDto.AuthorAvatarPath))
            .SelectExpression(parentReplyAuthorSubquery, nameof(PublicCommentDto.ReplyToAuthorName))
            .Select(x => x.CreatedAt);

        applyTargetFilter(builder);

        return builder
            .OrderBy(x => x.CreatedAt)
            .TieBreakBy(x => x.Id)
            .GetAllAsync<PublicCommentDto>(dataSource, ct);
    }

    /// <inheritdoc />
    public Task<DataTableResult<CommentListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        long? courseId = null,
        long? blogPostId = null,
        CancellationToken ct = default)
        => CreateScopedSource(TableSpec, courseId, blogPostId)
            .RunAsync<CommentListItemDto>(dataSource, filter, conditions, ct);

    /// <inheritdoc />
    public Task<DataTableResult<CommentTrashItemDto>> GetDeletedForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        long? courseId = null,
        long? blogPostId = null,
        CancellationToken ct = default)
        => CreateScopedSource(TrashSpec, courseId, blogPostId)
            .RunAsync<CommentTrashItemDto>(dataSource, filter, conditions, ct);

    /// <summary>Builds a DataTable source constrained to a single course or blog post when scoped.</summary>
    /// <param name="spec">The spec.</param>
    /// <param name="courseId">The course id.</param>
    /// <param name="blogPostId">The blog post id.</param>
    /// <returns>A source constrained to one course or blog post when scoped.</returns>
    private static SqlDataTableSource CreateScopedSource(
        SqlDataTableSpec spec,
        long? courseId,
        long? blogPostId)
    {
        var where = new SqlConditionWriter(spec.BaseWhere);

        if (courseId is { } cid)
        {
            where.Parameters.Add("__scopeCourseId", cid);
            where.BaseWhere += """ AND c."CourseId" = @__scopeCourseId""";
        }

        if (blogPostId is { } bid)
        {
            where.Parameters.Add("__scopeBlogPostId", bid);
            where.BaseWhere += """ AND c."BlogPostId" = @__scopeBlogPostId""";
        }

        return new SqlDataTableSource(
            spec.From,
            where,
            spec.Columns,
            spec.DefaultOrder,
            searchColumns: spec.SearchColumns);
    }

    /// <inheritdoc/>
    public Task<CommentDto?> GetByIdAsync(CommentId id, CancellationToken ct = default)
    {
        return DapperFluentQueryBuilder<CommentEntity>.Create($"{interactions}.Comments", x => x.Id)
            .Join<UserEntity>($"{identity}.Users", x => x.AuthorId, u => u.Id, "u")
            .Builder
            .LeftJoin<CourseEntity>($"{catalog}.Courses", x => x.CourseId, co => co.Id, "co")
            .Builder
            .LeftJoin<BlogPostEntity>($"{blog}.BlogPosts", x => x.BlogPostId, bp => bp.Id, "bp")
            .Builder
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Body)
            .Select(x => x.CourseId)
            .SelectExpression("co.\"Name\"", nameof(CommentDto.CourseName))
            .SelectExpression("co.\"Slug\"", nameof(CommentDto.CourseSlug))
            .Select(x => x.BlogPostId)
            .SelectExpression("bp.\"Title\"", nameof(CommentDto.BlogPostTitle))
            .SelectExpression("bp.\"Slug\"", nameof(CommentDto.BlogPostSlug))
            .Select(x => x.ParentId)
            .Select(x => x.AuthorId)
            .SelectExpression("u.\"FirstName\" || ' ' || u.\"LastName\"", nameof(CommentDto.AuthorName))
            .Select(x => x.CreatedAt)
            .Where(x => x.Id, id.Value)
            .IgnoreQueryFilters()
            .GetFirstOrDefaultAsync<CommentDto>(dataSource, ct);
    }

    /// <inheritdoc/>
    public async Task<bool> CourseExistsAsync(long courseId, CancellationToken ct = default)
    {
        var row = await DapperFluentQueryBuilder<CourseEntity>.Create($"{catalog}.Courses", x => x.Id)
            .Where(x => x.Id, courseId)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            .Limit(1)
            .GetFirstOrDefaultAsync<IdRow>(dataSource, ct);

        return row is not null;
    }

    /// <inheritdoc />
    public async Task<bool> BlogPostExistsAsync(long blogPostId, CancellationToken ct = default)
    {
        var row = await DapperFluentQueryBuilder<BlogPostEntity>.Create($"{blog}.BlogPosts", x => x.Id)
            .Where(x => x.Id, blogPostId)
            .Where(x => x.DisplayStatus, DisplayStatus.Published)
            .Limit(1)
            .GetFirstOrDefaultAsync<IdRow>(dataSource, ct);

        return row is not null;
    }

    private sealed record IdRow(long Id);
    #endregion
}

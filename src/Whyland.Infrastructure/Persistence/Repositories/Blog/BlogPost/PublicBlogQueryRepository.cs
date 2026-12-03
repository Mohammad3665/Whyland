using Whyland.Domain.Model.Blog.BlogPost.Repositories;
using Whyland.Shared.Dtos.Blog.PublicBlog;
using Whyland.Shared.Filters;

namespace Whyland.Infrastructure.Persistence.Repositories.Blog.BlogPost;

/// <summary>
/// Dapper-backed read side of the public blog (s13.1.5).
/// </summary>
/// <remarks>
/// Every statement starts from the published, non-deleted rows and joins only the category and the
/// author the card prints. The stored image path is turned into its public URL in SQL, exactly like a
/// course cover, so the database never owns the web root.
/// </remarks>
/// <param name="dataSource">The <see cref="NpgsqlDataSource"/> used to open pooled connections.</param>
public sealed class PublicBlogQueryRepository(NpgsqlDataSource dataSource) : IPublicBlogQueryRepository
{
    private const string blog = SchemaConstants.Blog;
    private const string interactions = SchemaConstants.Interactions;
    private const string identity = SchemaConstants.Identity;

    /// <summary>Every column a card needs; shared by the listing, the sidebar and the neighbours.</summary>
    private const string CardColumns = """
        p."Id",
        p."Title",
        p."ShortDescription",
        p."Slug",
        CASE WHEN p."Image" IS NULL OR p."Image" = '' THEN NULL
             WHEN p."Image" LIKE '/%' OR p."Image" LIKE 'http://%' OR p."Image" LIKE 'https://%' THEN p."Image"
             ELSE '/uploads/images/' || p."Image" END AS "ImageUrl",
        COALESCE(a."FirstName" || ' ' || a."LastName", 'وایلند') AS "AuthorName",
        COALESCE(bc."Name", '') AS "CategoryName",
        COALESCE(bc."Slug", '') AS "CategorySlug",
        p."CreatedAt"
        """;

    /// <summary>The two joins a card reads its category and author names from.</summary>
    private const string CardFrom = $"""
        {blog}."BlogPosts" p
        LEFT JOIN {blog}."BlogCategories" bc ON bc."Id" = p."CategoryId"
        LEFT JOIN {identity}."Users" a ON a."Id" = p."AuthorId"
        """;

    /// <summary>The visibility and deletion rule every public statement applies.</summary>
    private const string PublicWhere = """p."IsDeleted" = FALSE AND p."DisplayStatus" = 1""";

    /// <inheritdoc />
    public async Task<PagedResult<PublicBlogCardDto>> GetListAsync(
        int page,
        int pageSize,
        string? search,
        long? categoryId,
        string? sort = null,
        CancellationToken ct = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, 24);

        var where = PublicWhere;
        var parameters = new DynamicParameters();
        parameters.Add("Take", pageSize);
        parameters.Add("Skip", (page - 1) * pageSize);

        if (!string.IsNullOrWhiteSpace(search))
        {
            where += """
                 AND (p."Title" ILIKE @Search
                      OR p."ShortDescription" ILIKE @Search
                      OR p."Content" ILIKE @Search)
                """;
            parameters.Add("Search", $"%{search.Trim()}%");
        }

        if (categoryId is > 0)
        {
            where += """ AND p."CategoryId" = @CategoryId""";
            parameters.Add("CategoryId", categoryId.Value);
        }

        var orderBy = (sort ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "oldest" => """p."CreatedAt" ASC, p."Id" ASC""",
            "popular" => $"""
                COALESCE((
                    WITH RECURSIVE visible_comments AS (
                        SELECT c."Id"
                        FROM {interactions}."Comments" c
                        WHERE c."BlogPostId" = p."Id"
                          AND c."ParentId" IS NULL
                          AND c."IsDeleted" = FALSE
                        UNION ALL
                        SELECT child."Id"
                        FROM {interactions}."Comments" child
                        JOIN visible_comments vc ON child."ParentId" = vc."Id"
                        WHERE child."IsDeleted" = FALSE
                    )
                    SELECT count(*)::int FROM visible_comments
                ), 0) DESC, p."CreatedAt" DESC, p."Id" DESC
                """,
            _ => """p."CreatedAt" DESC, p."Id" DESC""",
        };

        var countSql = $"""
            SELECT count(*)::int
            FROM {CardFrom}
            WHERE {where}
            """;

        var pageSql = $"""
            SELECT {CardColumns}
            FROM {CardFrom}
            WHERE {where}
            ORDER BY {orderBy}
            OFFSET @Skip LIMIT @Take
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);

        var total = await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(countSql, parameters, cancellationToken: ct));

        var items = await connection.QueryAsync<PublicBlogCardDto>(
            new CommandDefinition(pageSql, parameters, cancellationToken: ct));

        return new PagedResult<PublicBlogCardDto>([.. items], page, pageSize, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PublicBlogCategoryDto>> GetCategoriesAsync(CancellationToken ct = default)
    {
        const string sql = $"""
            SELECT bc."Id",
                   bc."Name",
                   bc."Slug",
                   (SELECT count(*)::int
                    FROM {blog}."BlogPosts" p
                    WHERE p."CategoryId" = bc."Id"
                      AND p."IsDeleted" = FALSE
                      AND p."DisplayStatus" = 1) AS "PostCount"
            FROM {blog}."BlogCategories" bc
            WHERE bc."IsDeleted" = FALSE AND bc."IsActive" = TRUE
            ORDER BY bc."DisplayOrder", bc."Id"
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);

        var rows = await connection.QueryAsync<PublicBlogCategoryDto>(
            new CommandDefinition(sql, cancellationToken: ct));

        return [.. rows.Where(x => x.PostCount > 0)];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PublicBlogCardDto>> GetRecentAsync(int count, CancellationToken ct = default)
    {
        var sql = $"""
            SELECT {CardColumns}
            FROM {CardFrom}
            WHERE {PublicWhere}
            ORDER BY p."CreatedAt" DESC, p."Id" DESC
            LIMIT @Take
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);

        var rows = await connection.QueryAsync<PublicBlogCardDto>(
            new CommandDefinition(sql, new { Take = Math.Clamp(count, 1, 12) }, cancellationToken: ct));

        return [.. rows];
    }

    /// <inheritdoc />
    public async Task<PublicBlogPostDto?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var sql = $"""
            SELECT p."Id",
                   p."Title",
                   p."ShortDescription",
                   p."Content",
                   p."Slug",
                   CASE WHEN p."Image" IS NULL OR p."Image" = '' THEN NULL
                        WHEN p."Image" LIKE '/%' OR p."Image" LIKE 'http://%' OR p."Image" LIKE 'https://%' THEN p."Image"
                        ELSE '/uploads/images/' || p."Image" END AS "ImageUrl",
                   COALESCE(a."FirstName" || ' ' || a."LastName", 'وایلند') AS "AuthorName",
                   COALESCE(bc."Name", '') AS "CategoryName",
                   COALESCE(bc."Slug", '') AS "CategorySlug",
                   p."CreatedAt",
                   (WITH RECURSIVE visible_comments AS (
                        SELECT c."Id"
                        FROM {interactions}."Comments" c
                        WHERE c."BlogPostId" = p."Id"
                          AND c."ParentId" IS NULL
                          AND c."IsDeleted" = FALSE
                        UNION ALL
                        SELECT child."Id"
                        FROM {interactions}."Comments" child
                        JOIN visible_comments vc ON child."ParentId" = vc."Id"
                        WHERE child."IsDeleted" = FALSE
                    )
                    SELECT count(*)::int FROM visible_comments) AS "CommentCount"
            FROM {CardFrom}
            WHERE {PublicWhere} AND p."Slug" = @Slug
            LIMIT 1
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);

        return await connection.QueryFirstOrDefaultAsync<PublicBlogPostDto>(
            new CommandDefinition(sql, new { Slug = slug }, cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task<PublicBlogNeighboursDto> GetNeighboursAsync(
        DateTime createdAt,
        long id,
        CancellationToken ct = default)
    {
        var previousSql = $"""
            SELECT {CardColumns}
            FROM {CardFrom}
            WHERE {PublicWhere} AND (p."CreatedAt", p."Id") < (@CreatedAt, @Id)
            ORDER BY p."CreatedAt" DESC, p."Id" DESC
            LIMIT 1
            """;

        var nextSql = $"""
            SELECT {CardColumns}
            FROM {CardFrom}
            WHERE {PublicWhere} AND (p."CreatedAt", p."Id") > (@CreatedAt, @Id)
            ORDER BY p."CreatedAt" ASC, p."Id" ASC
            LIMIT 1
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);

        var parameters = new { CreatedAt = createdAt, Id = id };

        var previous = await connection.QueryFirstOrDefaultAsync<PublicBlogCardDto>(
            new CommandDefinition(previousSql, parameters, cancellationToken: ct));

        var next = await connection.QueryFirstOrDefaultAsync<PublicBlogCardDto>(
            new CommandDefinition(nextSql, parameters, cancellationToken: ct));

        return new PublicBlogNeighboursDto(previous, next);
    }
}

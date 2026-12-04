using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Blog.BlogCategory;
using BlogCategoryEntity = Whyland.Domain.Model.Blog.BlogCategory.Entities.BlogCategory;

namespace Whyland.Infrastructure.Persistence.Repositories.Blog.BlogCategory;

/// <summary>The Dapper query repository for the <c>BlogCategory</c> aggregate.</summary>
/// <param name="dataSource">
/// The <see cref="NpgsqlDataSource"/> used to open pooled connections to the PostgreSQL database.
/// </param>
public class BlogCategoryQueryRepository(NpgsqlDataSource dataSource) : IBlogCategoryQueryRepository
{
    const string blog = SchemaConstants.Blog;

    #region Computed columns

    // The blog taxonomy has no depth ceiling, so the level and the tree order cannot be
    // expressions over a fixed number of ancestors the way the course catalogue computes them. A
    // recursive walk produces both once, and the shared data-table engine still reads, sorts and
    // filters through one flat SELECT over its result.

    /// <summary>One row per live category with the level it sits on and the path that sorts the tree.</summary>
    /// <returns>The resulting value.</returns>
    private static readonly string TreeSource = $"""
        (
            WITH RECURSIVE tree AS (
                SELECT r."Id",
                       1 AS "Depth",
                       ARRAY[LPAD(r."DisplayOrder"::text, 10, '0'), LPAD(r."Id"::text, 19, '0')] AS "SortPath",
                       ARRAY[r."Id"] AS "Trail"
                FROM {blog}."BlogCategories" r
                WHERE r."IsDeleted" = FALSE
                  AND (r."ParentId" IS NULL
                       OR NOT EXISTS (SELECT 1
                                      FROM {blog}."BlogCategories" rp
                                      WHERE rp."Id" = r."ParentId" AND rp."IsDeleted" = FALSE))

                UNION ALL

                SELECT ch."Id",
                       t."Depth" + 1,
                       t."SortPath" || ARRAY[LPAD(ch."DisplayOrder"::text, 10, '0'), LPAD(ch."Id"::text, 19, '0')],
                       t."Trail" || ch."Id"
                FROM {blog}."BlogCategories" ch
                JOIN tree t ON t."Id" = ch."ParentId"
                WHERE ch."IsDeleted" = FALSE
                  AND NOT ch."Id" = ANY(t."Trail")
            )
            SELECT "Id", "Depth", "SortPath" FROM tree
        ) t
        """;

    /// <summary>How many live posts still point at the category; the delete guard reads this number.</summary>
    /// <returns>The resulting value.</returns>
    private static readonly string PostCountColumn = $"""
        (SELECT COUNT(*) FROM {blog}."BlogPosts" bp
         WHERE bp."CategoryId" = c."Id" AND bp."IsDeleted" = FALSE)::int
        """;

    #endregion

    /// <summary>The admin list of blog categories: one row per live category, joined to the tree walk for its level and sort path and to its parent for the name column.</summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {blog}."BlogCategories" c
            JOIN {TreeSource} ON t."Id" = c."Id"
            LEFT JOIN {blog}."BlogCategories" p ON p."Id" = c."ParentId" AND p."IsDeleted" = FALSE
            {SqlDataTableSpec.AuthorJoin("c", SqlDataTableSpec.CreatedByAlias, "CreatedBy")}
            {SqlDataTableSpec.AuthorJoin("c", SqlDataTableSpec.UpdatedByAlias, "UpdatedBy")}
            """,
        baseWhere: """c."IsDeleted" = FALSE""",
        defaultOrder: $"""t."SortPath" ASC, c."Id" ASC""",
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<BlogCategoryEntity>("c"),
            [
                ("ParentName", """p."Name" """, typeof(string)),
                ("Depth", """t."Depth" """, typeof(int)),
                ("PostCount", PostCountColumn, typeof(int)),
                .. SqlDataTableSpec.AuthorNames(),
            ]),
        searchColumns:
        [
            nameof(BlogCategoryEntity.Name),
            nameof(BlogCategoryEntity.LatinName),
            nameof(BlogCategoryEntity.Slug),
        ]);

    /// <summary>The trash list: the soft-deleted categories, newest deletion first.</summary>
    private static readonly SqlDataTableSpec TrashSpec = new(
        from: $"""
            {blog}."BlogCategories" c
            LEFT JOIN {blog}."BlogCategories" p ON p."Id" = c."ParentId"
            {SqlDataTableSpec.AuthorJoin("c", SqlDataTableSpec.CreatedByAlias, "CreatedBy")}
            {SqlDataTableSpec.AuthorJoin("c", SqlDataTableSpec.UpdatedByAlias, "UpdatedBy")}
            {SqlDataTableSpec.AuthorJoin("c", "du", "DeletedBy")}
            """,
        baseWhere: """c."IsDeleted" = TRUE""",
        defaultOrder: """c."DeletedAt" DESC, c."Id" DESC""",
        columns: SqlDataTableSpec.WithExtras(
            SqlDataTableSpec.ColumnsOf<BlogCategoryEntity>("c"),
            [
                ("ParentName", """p."Name" """, typeof(string)),
                ("DeletedByName", """du."FirstName" || ' ' || du."LastName" """, typeof(string)),
                .. SqlDataTableSpec.AuthorNames(),
            ]),
        searchColumns:
        [
            nameof(BlogCategoryEntity.Name),
            nameof(BlogCategoryEntity.LatinName),
            nameof(BlogCategoryEntity.Slug),
        ]);

    /// <inheritdoc/>
    public Task<DataTableResult<BlogCategoryListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<BlogCategoryListItemDto>(dataSource, filter, conditions, ct);

    /// <inheritdoc/>
    public Task<DataTableResult<BlogCategoryTrashItemDto>> GetDeletedForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TrashSpec.GetDataTableAsync<BlogCategoryTrashItemDto>(dataSource, filter, conditions, ct);
}

using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Authorization.Permission;
using Whyland.Shared.Dtos.Authorization.Role;
using Whyland.Shared.Filters;

using RoleEntity = Whyland.Domain.Model.Authorization.Role.Entities.Role;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Identity.Roles;

/// <summary>The Dapper query repository for the <c>Role</c> aggregate.</summary>
/// <param name="dataSource">The pooled PostgreSQL data source every statement runs on.</param>
public sealed class RoleQueryRepository(NpgsqlDataSource dataSource) : IRoleQueryRepository
{
    const string identity = SchemaConstants.Identity;

    #region Roles

    /// <summary>The roles catalog: the role row itself, plus the two counts the table shows as correlated subqueries.</summary>
    private static readonly SqlDataTableSpec TableSpec = new(
        from: $"""
            {identity}."Roles" r
            {SqlDataTableSpec.AuthorJoin("r", SqlDataTableSpec.CreatedByAlias, "CreatedBy")}
            {SqlDataTableSpec.AuthorJoin("r", SqlDataTableSpec.UpdatedByAlias, "UpdatedBy")}
            """,
        baseWhere: """r."IsDeleted" = FALSE""",
        defaultOrder: """r."Title" ASC""",
        columns: SqlDataTableSpec.WithExtras(
            // The deletion columns are hidden from the picker: a listed column is reachable by name
            // from a request, and a live-row filter is this query's own business, not the operator's.
            SqlDataTableSpec.ColumnsOf<RoleEntity>("r", ["IsDeleted", "DeletedAt", "DeletedBy"]),
            [
                ("UserCount",
                    $"""(SELECT COUNT(*) FROM {identity}."UserRoles" ur WHERE ur."RoleId" = r."Id")""",
                    typeof(long)),
                ("PermissionCount",
                    $"""(SELECT COUNT(*) FROM {identity}."RolePermissions" rp WHERE rp."RoleId" = r."Id")""",
                    typeof(long)),
                .. SqlDataTableSpec.AuthorNames(),
            ]));

    /// <inheritdoc/>
    public Task<DataTableResult<RoleListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default)
        => TableSpec.GetDataTableAsync<RoleListItemDto>(dataSource, filter, conditions, ct);

    /// <summary>Returns the soft-deleted roles, newest deletion first, with the same counts and author names the live catalog shows.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The soft-deleted roles.</returns>
    public Task<IReadOnlyList<RoleTrashItemDto>> GetDeletedAsync(CancellationToken ct = default)
    {
        var idColumn = DapperFluentQueryBuilder<RoleEntity>.RootColumn(nameof(RoleEntity.Id));

        return DapperFluentQueryBuilder<RoleEntity>.Create(
                $"{identity}.Roles",
                x => x.Id,
                x => x.Name,
                x => x.Title,
                x => x.IsSystem,
                x => x.CreatedAt,
                x => x.DeletedAt)
            .SelectExpression(
                $"(SELECT COUNT(*) FROM {identity}.\"UserRoles\" ur WHERE ur.\"RoleId\" = {idColumn})",
                nameof(RoleTrashItemDto.UserCount))
            .SelectExpression(
                $"(SELECT COUNT(*) FROM {identity}.\"RolePermissions\" rp WHERE rp.\"RoleId\" = {idColumn})",
                nameof(RoleTrashItemDto.PermissionCount))
            .LeftJoin<UserEntity>($"{identity}.Users", x => x.CreatedBy, u => u.Id, "cu")
            .Builder
            .SelectExpression("cu.\"FirstName\" || ' ' || cu.\"LastName\"", nameof(RoleTrashItemDto.CreatedByName))
            .LeftJoin<UserEntity>($"{identity}.Users", x => x.DeletedBy, u => u.Id, "du")
            .Builder
            .SelectExpression("du.\"FirstName\" || ' ' || du.\"LastName\"", nameof(RoleTrashItemDto.DeletedByName))
            .Where(x => x.IsDeleted, true)
            .IgnoreQueryFilters()
            .OrderBy(x => x.DeletedAt, true)
            .GetAllAsync<RoleTrashItemDto>(dataSource, ct);
    }

    // The grant table has no soft-delete column of its own, so the live-row guard belongs on the
    // permission this reads back: a retired key must not come pre-selected into the editor.
    /// <inheritdoc/>
    public async Task<IReadOnlyList<PermissionId>> GetGrantedPermissionIdsAsync(
        RoleId roleId,
        CancellationToken ct = default)
    {
        var ids = await DapperFluentQueryBuilder<RolePermission>
            .Create($"{identity}.RolePermissions", x => x.PermissionId)
            .Where(x => x.RoleId, roleId.Value)
            .Join<Permission>($"{identity}.Permissions", rp => rp.PermissionId, p => p.Id)
            .WhereFrom<Permission>(p => p.IsDeleted, false)
            .OrderBy(nameof(RolePermission.PermissionId))
            .GetAllAsync<long>(dataSource, ct);

        return ids.Select(PermissionId.From).ToList();
    }

    #endregion

    #region Permissions

    // Only the three columns the tree needs are listed, in the order PermissionOptionDto declares
    // them: Dapper binds the result set onto that constructor and reports a mismatch when it does not.
    /// <inheritdoc/>
    public Task<IReadOnlyList<PermissionOptionDto>> GetPermissionsAsync(CancellationToken ct = default)
        => DapperFluentQueryBuilder<Permission>.Create($"{identity}.Permissions", x => x.Id)
            .Where(x => x.IsDeleted, false)
            .ClearSelect()
            .Select(x => x.Id)
            .Select(x => x.Key)
            .Select(x => x.Name)
            .OrderBy(nameof(Permission.Key))
            .GetAllAsync<PermissionOptionDto>(dataSource, ct);

    #endregion
}

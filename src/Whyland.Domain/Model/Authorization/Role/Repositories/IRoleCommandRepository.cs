using RoleEntity = Whyland.Domain.Model.Authorization.Role.Entities.Role;

namespace Whyland.Domain.Model.Authorization.Role.Repositories;

/// <summary>Command-side repository for the Role aggregate. Implemented with EF Core (change tracking); persistence goes through <c>IUnitOfWork.SaveAsync()</c> — this interface never saves on its own.</summary>
public interface IRoleCommandRepository
{
    #region Reads

    /// <summary>Returns the tracked role, or null when there is none with that identifier. Soft-deleted rows are already hidden by the global query filter, so a deleted role reads as missing.</summary>
    /// <param name="id">Role identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<RoleEntity?> GetByIdAsync(RoleId id, CancellationToken ct = default);

    /// <summary>Returns one trashed role, lifting the soft-delete filter.</summary>
    /// <param name="id">Role identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<RoleEntity?> GetDeletedByIdAsync(RoleId id, CancellationToken ct = default);

    /// <summary>Whether another live role already uses this name.</summary>
    /// <param name="name">The name to look for.</param>
    /// <param name="excludeId">A row that must not count against itself, when editing.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when another live role already uses the name.</returns>
    Task<bool> IsNameTakenAsync(string name, RoleId? excludeId = null, CancellationToken ct = default);

    /// <summary>The identifiers that do not resolve to a live permission.</summary>
    /// <param name="permissionIds">The identifiers to resolve.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The identifiers with no permission behind them; empty when the whole set is valid.</returns>
    Task<IReadOnlyCollection<PermissionId>> GetUnknownPermissionIdsAsync(
        IReadOnlyCollection<PermissionId> permissionIds,
        CancellationToken ct = default);

    #endregion

    #region Writes

    /// <summary>Stages a new role; persisted on SaveAsync.</summary>
    /// <param name="role">The role to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(RoleEntity role, CancellationToken ct = default);

    /// <summary>Marks the role as deleted (hidden by the global query filter).</summary>
    /// <param name="role">The tracked role to soft-delete.</param>
    void SoftDelete(RoleEntity role);

    /// <summary>Clears the role's deletion stamp.</summary>
    /// <param name="role">The tracked role to restore.</param>
    void Restore(RoleEntity role);

    /// <summary>Removes the role row for good.</summary>
    /// <param name="role">The tracked role to purge.</param>
    void Purge(RoleEntity role);

    /// <summary>Makes the role's grant set exactly the given identifiers; the change is staged until the next save.</summary>
    /// <param name="roleId">The role whose grants are being rewritten.</param>
    /// <param name="permissionIds">The full set of permissions the role should end up with.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ReplacePermissionsAsync(
        RoleId roleId,
        IReadOnlyCollection<PermissionId> permissionIds,
        CancellationToken ct = default);

    /// <summary>Removes the role from every user that currently holds it.</summary>
    /// <param name="roleId">The role being detached.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>How many assignments were removed.</returns>
    Task<int> DetachUsersAsync(RoleId roleId, CancellationToken ct = default);

    #endregion
}

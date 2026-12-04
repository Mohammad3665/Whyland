using Whyland.Shared.Dtos.Authorization.Role;
using Whyland.Shared.Dtos.Identity.User;
using Whyland.Shared.Filters;

using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Domain.Model.Identity.User.Repositories;

/// <summary>Query-side repository for the User aggregate: single-row auth reads plus the admin catalog and details reads.</summary>
public interface IUserQueryRepository
{
    /// <summary>Returns the active, non-deleted user with the given phone, or null.</summary>
    /// <param name="phoneNumber">The phone number to resolve the account by.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserEntity?> GetByPhoneAsync(string phoneNumber, CancellationToken ct = default);

    /// <summary>Returns the stored account row for an id, or null when there is none.</summary>
    /// <param name="userId">The account identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserEntity?> GetByIdAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns the effective permission keys of a user (union of all its roles' permissions). These keys become the "permissions" claims.</summary>
    /// <param name="userId">The account whose effective permissions are read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The permission keys the account holds.</returns>
    Task<IReadOnlyList<string>> GetPermissionKeysAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns the few columns a header user menu displays — name, phone and avatar — in one read, or null when the account is gone.</summary>
    /// <param name="userId">The signed-in account.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserMenuDto?> GetMenuAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Reads the admin users table through the generic filter pipeline: every condition (field/operator/value) and the sort column are resolved against the account properties, so a new column never needs its own query.</summary>
    /// <param name="filter">Paging, sorting and the search field/value.</param>
    /// <param name="conditions">Extra conditions ANDed with the search.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>One page of users for the admin table.</returns>
    Task<DataTableResult<UserListItemDto>> GetForDataTableAsync(
        DataTableFilter filter,
        IReadOnlyList<FilterCondition>? conditions = null,
        CancellationToken ct = default);

    /// <summary>Reads everything the admin details modal shows for one account: identity fields, password state, roles, profile data, provider links and the login-security counters.</summary>
    /// <param name="userId">The account to read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserDetailsDto?> GetDetailsAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Returns every role that can be assigned to a user, ordered by title. Non-system roles included so the admin can create and assign its own ones.</summary>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The roles the editor may assign.</returns>
    Task<IReadOnlyList<RoleOptionDto>> GetAssignableRolesAsync(CancellationToken ct = default);

    /// <summary>Returns the accounts that hold <paramref name="permissionKey"/> through their roles.</summary>
    /// <param name="permissionKey">The permission key the account must own, e.g. "user.create".</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The users the picker offers.</returns>
    Task<IReadOnlyList<UserOptionDto>> GetUserOptionsAsync(
        string permissionKey,
        CancellationToken ct = default);
}

using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Domain.Model.Identity.User.Repositories;

/// <summary>Command-side repository for the User aggregate: the writes the login flow needs plus the account mutations made from the admin users page.</summary>
public interface IUserCommandRepository
{
    /// <summary>Stages a new user (auto-registration on first verified OTP); persisted on SaveAsync.</summary>
    /// <param name="user">The user entity to add.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task AddAsync(UserEntity user, CancellationToken ct = default);

    /// <summary>Replaces a user's role assignments with <paramref name="roleIds"/>; persisted on SaveAsync.</summary>
    /// <param name="userId">The account whose role assignments are replaced.</param>
    /// <param name="roleIds">The complete set of role identifiers the account should end up with.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task ReplaceRolesAsync(UserId userId, IReadOnlyCollection<RoleId> roleIds, CancellationToken ct = default);

    /// <summary>Grants the ordinary-user role to an account that does not hold it yet — the step every creation path takes (self-registration, provider sign-in, an operator typing a user in) so "has at least the User role" needs no exception anywhere. Persisted on SaveAsync.</summary>
    /// <param name="userId">The account that must hold the ordinary-user role.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task EnsureDefaultRoleAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Stamps LastLoginAt on the tracked user; persisted on SaveAsync.</summary>
    /// <param name="user">The tracked user entity to stamp.</param>
    void TouchLastLogin(UserEntity user);

    /// <summary>Returns the tracked, non-deleted user whose phone number equals <paramref name="phoneNumber"/>, including deactivated accounts so the caller can tell "no such account" from "account disabled".</summary>
    /// <param name="phoneNumber">The phone number to resolve the account by.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserEntity?> GetTrackedByPhoneAsync(string phoneNumber, CancellationToken ct = default);

    /// <summary>Returns the tracked, non-deleted user that already owns <paramref name="email"/>, so an address released by an external provider is never attached to a second account.</summary>
    /// <param name="email">The email address to resolve the account by.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserEntity?> GetTrackedByEmailAsync(string email, CancellationToken ct = default);

    /// <summary>Returns the tracked, non-deleted user with the given id, or null.</summary>
    /// <param name="id">The account identifier.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserEntity?> GetTrackedByIdAsync(UserId id, CancellationToken ct = default);

    /// <summary>Returns true when the account holds the role named <paramref name="roleName"/>, so the admin page can refuse to lock itself out of the panel.</summary>
    /// <param name="userId">The account whose role membership is checked.</param>
    /// <param name="roleName">The role name to check for.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>True when the account holds the role.</returns>
    Task<bool> IsInRoleAsync(UserId userId, string roleName, CancellationToken ct = default);

    /// <summary>Returns the tracked profile row of an account, or null when the account has none yet.</summary>
    /// <param name="userId">The account whose profile is read.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>The requested value, or null when it does not exist.</returns>
    Task<UserProfileEntity?> GetTrackedProfileAsync(UserId userId, CancellationToken ct = default);

    /// <summary>Attaches a new profile row so the next save of the unit of work writes it.</summary>
    /// <param name="profile">The row built by <c>UserProfile.Create</c>.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    Task AddProfileAsync(UserProfileEntity profile, CancellationToken ct = default);
}

namespace Whyland.Shared.Dtos.Identity.User;

/// <summary>One row of the admin users table.</summary>
/// <param name="Id">The user identifier.</param>
/// <param name="FirstName">Given name.</param>
/// <param name="LastName">Family name.</param>
/// <param name="Email">Stored e-mail, when present.</param>
/// <param name="PhoneNumber">Stored phone number — the sign-in and recovery identifier.</param>
/// <param name="IsActive">Whether the account may authenticate.</param>
/// <param name="LastLoginAt">UTC time of the last successful login, when any.</param>
/// <param name="Avatar">Public URL of the instructor image or the profile avatar; null means the row shows initials.</param>
public sealed record UserListItemDto(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email,
    string? PhoneNumber,
    bool IsActive,
    DateTime? LastLoginAt,
    string? Avatar);

namespace Whyland.Application.Features.Admin.Users.Commands.Create;

/// <summary>Creates an account from the admin users modal and returns its identifier.</summary>
/// <param name="FirstName">Given name.</param>
/// <param name="LastName">Family name.</param>
/// <param name="Email">Optional e-mail; unique when present.</param>
/// <param name="PhoneNumber">Optional phone number; the sign-in and recovery identifier, unique when present.</param>
/// <param name="Password">Initial plaintext password; only its hash is stored.</param>
/// <param name="IsActive">Whether the account may authenticate.</param>
/// <param name="RoleIds">Roles assigned to the account.</param>
public sealed record CreateUserCommand(
    string FirstName,
    string LastName,
    string? Email,
    string? PhoneNumber,
    string Password,
    bool IsActive,
    List<RoleId> RoleIds) : ICommand<UserId>;

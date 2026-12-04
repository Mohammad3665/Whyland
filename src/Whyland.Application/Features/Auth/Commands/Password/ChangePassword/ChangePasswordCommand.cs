namespace Whyland.Application.Features.Auth.Password.ChangePassword;

/// <summary>Replaces the password of an account that already has one.</summary>
/// <param name="UserId">The signed-in user, taken from the cookie claims by the web layer.</param>
/// <param name="CurrentPassword">The stored password, proved before the new one is written.</param>
/// <param name="NewPassword">The replacement password; never logged or persisted in plaintext.</param>
public sealed record ChangePasswordCommand(
    UserId UserId,
    string CurrentPassword,
    string NewPassword
) : ICommand;

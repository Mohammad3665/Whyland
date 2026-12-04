namespace Whyland.Application.Features.Auth.Login.LoginWithPassword;

/// <summary>Signs a user in with a locally stored password.</summary>
/// <param name="PhoneNumber">The verified phone number of the account.</param>
/// <param name="Password">The plaintext password; never logged or persisted.</param>
public sealed record LoginWithPasswordCommand(string PhoneNumber, string Password) : ICommand<AuthenticatedUserDto>;

namespace Whyland.Application.Features.Auth.Password.ForgotPassword;

/// <summary>Starts the "forgot password" flow: a six-digit code of the <c>PasswordReset</c> purpose is texted to the account's number.</summary>
/// <param name="PhoneNumber">The number entered by the user; normalized before the lookup.</param>
public sealed record ForgotPasswordCommand(string PhoneNumber) : ICommand;

namespace Whyland.Application.Features.Auth.Password.VerifyPhoneBinding;

/// <summary>
/// Proves and attaches the phone number a signed-in account is missing (s5.4). Unlike
/// <c>SetPasswordCommand</c> it writes no password: a Google-provisioned account can have a verified
/// number without ever having one.
/// </summary>
/// <param name="UserId">The signed-in user, taken from the cookie claims by the web layer.</param>
/// <param name="PhoneNumber">The number as typed, in any Persian/international spelling.</param>
/// <param name="Code">The six-digit code, already reduced to Latin digits by the web layer.</param>
public sealed record VerifyPhoneBindingCommand(
    UserId UserId,
    string PhoneNumber,
    string Code
) : ICommand;

namespace Whyland.Application.Features.Auth.Login.VerifyLoginCode;

/// <summary>Verifies a one-time login code for a phone number.</summary>
/// <param name="PhoneNumber">The phone number the code was issued for.</param>
/// <param name="Code">The login code entered by the user, already reduced to Latin digits by the web layer.</param>
public sealed record VerifyLoginCodeCommand(string PhoneNumber, string Code)
    : ICommand<VerifyLoginResultDto>;

namespace Whyland.Application.Features.Auth.Login.RequestLoginCode;

/// <summary>Requests a one-time login code be sent to the given phone number.</summary>
/// <param name="PhoneNumber">The raw phone number the code is sent to.</param>
public sealed record RequestLoginCodeCommand(string PhoneNumber) : ICommand;

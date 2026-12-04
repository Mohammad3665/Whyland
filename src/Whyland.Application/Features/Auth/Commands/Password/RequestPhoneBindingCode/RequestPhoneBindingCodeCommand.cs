namespace Whyland.Application.Features.Auth.Password.RequestPhoneBindingCode;

/// <summary>Asks for an SMS code that proves the signed-in user owns the phone number they want to attach to the account.</summary>
/// <param name="UserId">The signed-in user, taken from the cookie claims by the web layer.</param>
/// <param name="PhoneNumber">The number to bind, in any Persian/international spelling.</param>
public sealed record RequestPhoneBindingCodeCommand(
    UserId UserId,
    string PhoneNumber
) : ICommand;

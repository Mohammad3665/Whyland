namespace Whyland.Application.Features.Profile.Commands.UpdateProfile;

/// <summary>
/// Command that rewrites the signed-in account's editable details: name and e-mail on the account,
/// birth date and gender on the profile row, and optionally a new avatar.
/// </summary>
/// <remarks>
/// The phone number is deliberately absent. It is the sign-in and recovery channel, so it only changes
/// through a flow that proves the new number with an OTP, never by typing it into a form.
/// </remarks>
/// <param name="UserId">The account being edited; taken from the cookie, never from the form.</param>
/// <param name="FirstName">The given name.</param>
/// <param name="LastName">The family name.</param>
/// <param name="Email">The e-mail address, or null to clear it.</param>
/// <param name="BirthDate">The date of birth, or null to clear it.</param>
/// <param name="Gender">The gender, or null to clear it.</param>
/// <param name="Avatar">A newly uploaded avatar, when the form carried one.</param>
/// <param name="RemoveAvatar">True when the owner asked for the current avatar to be removed.</param>
public sealed record UpdateProfileCommand(
    UserId UserId,
    string FirstName,
    string LastName,
    string? Email,
    DateOnly? BirthDate,
    Gender? Gender,
    ProfileAvatarUpload? Avatar,
    bool RemoveAvatar) : ICommand;

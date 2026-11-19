using System.Diagnostics;
using Whyland.Application.Common.Observability;
using Whyland.Application.Features.Profile;

namespace Whyland.Application.Features.Auth.ExternalLogin;

/// <summary>
/// Handles <see cref="ExternalLoginCallbackCommand"/> (s5.4).
/// <para>
/// A known provider id signs the linked account in. An unknown one is provisioned on the spot —
/// with no phone number, because the point of signing in with Google is not to enter one. The phone
/// is collected later, and only when the user sets a password that must stay recoverable by SMS.
/// </para>
/// </summary>
/// <param name="unitOfWork">Reads and writes the provider link, the user row, its profile and its permissions.</param>
/// <param name="logger">The logger used when the provider picture cannot be stored.</param>
/// <param name="storage">Stores the downloaded provider picture like a regular avatar upload.</param>
/// <param name="imageFetcher">Downloads the picture the provider published for the account.</param>
public sealed class ExternalLoginCallbackCommandHandler(
    IUnitOfWork unitOfWork,
    ILogger<ExternalLoginCallbackCommandHandler> logger,
    IImageStorageService storage,
    IRemoteImageFetcher imageFetcher
) : ICommandHandler<ExternalLoginCallbackCommand, AuthenticatedUserDto>
{
    /// <summary>Returns the linked account, or the one just created for this provider identity.</summary>
    public async Task<Result<AuthenticatedUserDto>> Handle(ExternalLoginCallbackCommand command, CancellationToken ct)
    {
        using var activity = WhylandTelemetry.Auth.StartActivity("auth.login.external");

        var identity = command.Identity;
        activity?.SetTag("auth.provider", identity.Provider);
        var link = await unitOfWork.ExternalLoginCommandRepository
            .GetByProviderKeyAsync(identity.Provider, identity.ProviderKey, ct);

        if (link is null)
            return await ProvisionAsync(identity, ct);

        var user = await unitOfWork.UserCommandRepository.GetTrackedByIdAsync(link.UserId, ct);

        // A deactivated or deleted account must not authenticate through its provider link.
        if (user is null || !user.IsActive)
            return UserErrors.InvalidCredentials();

        // The profile row exists for every account that signs in through a provider, and carries what
        // the provider published — the picture, plus the birthday and gender when it releases them. An
        // account that signed in before this step existed gets the row on its next sign-in, and a value
        // the owner already filled in is never replaced.
        if (await EnsureProfileAsync(user, identity, ct)
            && (await unitOfWork.SaveAsync(ct)).IsFailure)
        {
            // Profile details are secondary data; they must never keep the account out of its session.
            logger.LogWarning(
                "The provider details of account {UserId} could not be stored.", user.Id.Value);
        }

        return await AuthenticatedAsync(user, ct);
    }

    /// <summary>
    /// Creates the account a first-time Google sign-in stands for: the names and e-mail the provider
    /// released, no phone, no password, plus the link that makes the next sign-in resolve to this row.
    /// </summary>
    private async Task<Result<AuthenticatedUserDto>> ProvisionAsync(ExternalIdentityDto identity, CancellationToken ct)
    {
        var email = string.IsNullOrWhiteSpace(identity.Email) ? null : identity.Email.Trim();

        // An e-mail claim is a hint, never a proof of ownership, so it must not link this Google
        // identity to the account that already uses it — and the partial unique index on Users.Email
        // forbids keeping the address either, so the new row is created without it.
        if (email is not null
            && await unitOfWork.UserCommandRepository.GetTrackedByEmailAsync(email, ct) is not null)
        {
            email = null;
        }

        var firstName = identity.FirstName.Trim();
        var lastName = identity.LastName.Trim();

        // Some Google accounts release only an e-mail, never a name; FirstName is required and is
        // what the header shows, so the local part of the address stands in for it.
        if (firstName.Length == 0 && email is not null)
            firstName = email.Split('@')[0];

        // No phone number and no password: this account signs in through the provider link only,
        // and a number is asked for if and when it decides to have a password (s5.4).
        var created = User.Create(
            Clip(firstName, User.MaxFirstNameLength)!, Clip(lastName, User.MaxLastNameLength)!, email: Clip(email, User.MaxEmailLength));

        // A provider that releases neither a name nor an e-mail cannot become an account with anything
        // to show in the header. The sign-in path answers one generic failure for every reason it
        // cannot let someone in, so it does here either.
        if (created.IsFailure)
            return UserErrors.LoginFailed();

        var user = created.Data!;
        user.RecordSuccessfulLogin(DateTime.UtcNow);

        await unitOfWork.UserCommandRepository.AddAsync(user, ct);

        // Staged before the save below, so the account and the profile it arrives with are one write.
        await EnsureProfileAsync(user, identity, ct);

        // The two claim values come from the provider, so the entity checks their shape. Nothing is
        // persisted on a refusal: the account staged above is only written by the save below.
        var link = Domain.Model.Identity.ExternalLogin.Entities.ExternalLogin.Create(
            user.Id, identity.Provider, identity.ProviderKey);

        if (link.IsFailure)
            return UserErrors.LoginFailed();

        await unitOfWork.ExternalLoginCommandRepository.AddAsync(link.Data!, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        if (saveResult.IsFailure)
            return UserErrors.LoginFailed();

        // A provisioned account is an account: it gets the ordinary-user role like every other one,
        // before the cookie reads the permissions that role resolves to.
        await unitOfWork.UserCommandRepository.EnsureDefaultRoleAsync(user.Id, ct);

        var grantResult = await unitOfWork.SaveAsync(ct);
        if (grantResult.IsFailure)
            return UserErrors.LoginFailed();

        return await AuthenticatedAsync(user, ct);
    }

    /// <summary>Shapes the cookie payload for a user, including its effective permissions.</summary>
    private async Task<Result<AuthenticatedUserDto>> AuthenticatedAsync(
        User user,
        CancellationToken ct)
    {
        var permissions = await unitOfWork.UserQueryRepository.GetPermissionKeysAsync(user.Id, ct);

        // Signed in through the provider, whether the account already existed or was provisioned by
        // this same callback (s14.4.2).
        Activity.Current?.SetTag("auth.method", "google");
        WhylandTelemetry.LoginSucceeded("google");

        return new AuthenticatedUserDto(
            user.Id.Value,
            $"{user.FirstName} {user.LastName}".Trim(),
            permissions);
    }

    /// <summary>
    /// Opens the profile row of an account that signs in through a provider and copies into it the
    /// details the provider released, so a Google sign-in already has a face and a filled-in profile.
    /// <para>
    /// Every account gets the row, even one whose provider released nothing: the row is where the
    /// owner's avatar, birthday and gender live, and provider sign-in used to leave the account
    /// without one. Values are only written into fields that are still empty — what the owner entered
    /// on the edit-profile page always wins over a claim — and a provider picture that used to be
    /// hotlinked is replaced by the copy stored on this server.
    /// </para>
    /// <para>
    /// Google's user-info carries the names, the e-mail and the picture; the birthday and the gender
    /// come from its People API and are only present when <c>Auth:GoogleReadPersonalDetails</c> is on.
    /// Whatever is not released stays empty for the owner to fill in.
    /// </para>
    /// </summary>
    /// <param name="user">The tracked account whose profile receives the details.</param>
    /// <param name="identity">The claims the provider released.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>True when a profile row or one of its values was staged for the next save.</returns>
    private async Task<bool> EnsureProfileAsync(User user, ExternalIdentityDto identity, CancellationToken ct)
    {
        var avatar = await ProviderAvatarAsync(identity.Picture, ct);
        var birthDate = ProviderBirthDate(identity.BirthDate);
        var gender = ProviderGender(identity.Gender);

        try
        {
            var profile = await unitOfWork.UserCommandRepository.GetTrackedProfileAsync(user.Id, ct);

            if (profile is null)
            {
                var created = UserProfile.Create(user.Id);
                if (created.IsFailure)
                    return false;

                profile = created.Data!;

                if (avatar is not null)
                    profile.SetAvatar(avatar);

                if (birthDate is not null || gender is not null)
                    profile.UpdatePersonal(birthDate, gender);

                await unitOfWork.UserCommandRepository.AddProfileAsync(profile, ct);
                return true;
            }

            var changed = false;

            // An avatar the owner uploaded belongs to them, so it wins over the provider's. An
            // absolute URL is a provider picture stored before it was copied to this server, and
            // replacing it with the local copy is not an override: the owner never chose that value.
            if ((string.IsNullOrWhiteSpace(profile.Avatar) || IsProviderUrl(profile.Avatar))
                && avatar is not null
                && !string.Equals(profile.Avatar, avatar, StringComparison.Ordinal))
            {
                changed |= profile.SetAvatar(avatar).IsSuccess;
            }

            // Same rule for the personal details: the provider only fills what is still blank.
            var nextBirthDate = profile.BirthDate ?? birthDate;
            var nextGender = profile.Gender ?? gender;

            if (nextBirthDate != profile.BirthDate || nextGender != profile.Gender)
                changed |= profile.UpdatePersonal(nextBirthDate, nextGender).IsSuccess;

            return changed;
        }
        catch (Exception ex)
        {
            // Profile details must never stand between the account and its sign-in.
            logger.LogWarning(ex, "The provider details of account {UserId} could not be stored.", user.Id.Value);
            return false;
        }
    }

    /// <summary>
    /// The provider picture, ready to be written into the avatar column.
    /// <para>
    /// It is downloaded and stored on this server whenever that is possible, so the account page
    /// serves it from the upload root: Google's URL points at a CDN that a visitor's browser may not
    /// reach, and it is not permanent. Only when the download cannot be made is the provider URL kept
    /// as it arrived, which is what a row stored before this step always holds.
    /// </para>
    /// </summary>
    /// <param name="picture">The picture claim of the external identity.</param>
    /// <param name="ct">A token to cancel the download and the write.</param>
    private async Task<string?> ProviderAvatarAsync(string? picture, CancellationToken ct)
    {
        var url = ProviderAvatar(picture);
        if (url is null)
            return null;

        var image = await imageFetcher.FetchAsync(url, ct);
        if (image is null)
            return url;

        try
        {
            await using var content = image.Content;

            var stored = await ProfileImageStore.SaveAsync(
                storage,
                new ProfileAvatarUpload(content, image.FileName, image.ContentType, image.Length),
                ct);

            return stored.IsSuccess ? stored.Data!.RelativePath : url;
        }
        catch (Exception ex)
        {
            // A picture that cannot be processed keeps the provider URL, exactly like before.
            logger.LogWarning(ex, "The provider avatar could not be stored; the provider URL is kept.");
            return url;
        }
    }

    /// <summary>
    /// Tells whether a stored avatar is a URL the provider published rather than a path this server
    /// wrote, which is how avatars were stored before the picture was downloaded and kept locally.
    /// </summary>
    /// <param name="avatar">The value in the avatar column.</param>
    private static bool IsProviderUrl(string? avatar) =>
        avatar is not null &&
        (avatar.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
         avatar.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The provider picture as it can be stored: an absolute http(s) URL that fits the avatar column.
    /// Anything else is dropped, because truncating a URL to the column length would store a broken one.
    /// </summary>
    /// <param name="picture">The picture claim of the external identity.</param>
    private static string? ProviderAvatar(string? picture)
    {
        var value = picture?.Trim();

        if (string.IsNullOrEmpty(value) || value.Length > UserProfile.MaxAvatarLength)
            return null;

        return value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? value
            : null;
    }

    /// <summary>
    /// The provider birthday as it can be stored: a real date that is not in the future. A birthday
    /// the account hid its year for arrives without one and cannot be stored, so it is dropped.
    /// </summary>
    /// <param name="birthDate">The birthday claim of the external identity, when any.</param>
    private static DateOnly? ProviderBirthDate(DateOnly? birthDate) =>
        birthDate is { } date && date <= DateOnly.FromDateTime(DateTime.UtcNow) ? date : null;

    /// <summary>
    /// The provider gender mapped onto the two values the profile models. Anything else — Google's
    /// "other" or "unspecified" — is dropped rather than guessed.
    /// </summary>
    /// <param name="gender">The gender claim of the external identity, e.g. "male".</param>
    private static Gender? ProviderGender(string? gender) =>
        Enum.TryParse<Gender>(gender?.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : null;

    /// <summary>Cuts a provider-supplied value to the column length instead of failing the insert.</summary>
    private static string? Clip(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}

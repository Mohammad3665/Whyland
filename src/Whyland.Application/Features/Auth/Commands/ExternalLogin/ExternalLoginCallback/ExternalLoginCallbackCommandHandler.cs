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
        var profileSync = await EnsureProfileAsync(user, identity, ct);

        if (profileSync.Changed && (await unitOfWork.SaveAsync(ct)).IsFailure)
        {
            // Profile details are secondary data; they must never keep the account out of its session.
            logger.LogWarning(
                "The provider details of account {UserId} could not be stored.", user.Id.Value);

            // The picture was written for a row that was not saved, so nothing points at it.
            await DiscardAvatarAsync(profileSync.StoredAvatar, ct);
        }

        return await AuthenticatedAsync(user, ct);
    }

    /// <summary>
    /// Creates the account a first-time Google sign-in stands for: the names and e-mail the provider
    /// released, no phone, no password, plus the link that makes the next sign-in resolve to this row.
    /// <para>
    /// When the provider vouches for an address that already has an account here, that account is the
    /// person signing in — the sign-in links to it instead of opening a second row without the e-mail
    /// and without the profile details the person had already filled in.
    /// </para>
    /// </summary>
    private async Task<Result<AuthenticatedUserDto>> ProvisionAsync(ExternalIdentityDto identity, CancellationToken ct)
    {
        var email = string.IsNullOrWhiteSpace(identity.Email) ? null : identity.Email.Trim();

        // Only an address the provider itself verified is matched: an unverified claim belongs to
        // nobody, and linking on it would hand one person's account to another.
        if (email is not null && identity.EmailVerified
            && await unitOfWork.UserCommandRepository.GetTrackedByEmailAsync(email, ct) is { } existing)
        {
            return await LinkAsync(existing, identity, ct);
        }

        var firstName = identity.FirstName.Trim();
        var lastName = identity.LastName.Trim();

        // Some Google accounts release only an e-mail, never a name; FirstName is required and is
        // what the header shows, so the local part of the address stands in for it.
        if (firstName.Length == 0 && email is not null)
            firstName = email.Split('@')[0];

        // No phone number and no password: this account signs in through the provider link only,
        // and a number is asked for if and when it decides to have a password (s5.4). The address is
        // kept because no row uses it — the branch above proved that.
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
        var profileSync = await EnsureProfileAsync(user, identity, ct);

        // The two claim values come from the provider, so the entity checks their shape. Nothing is
        // persisted on a refusal: the account staged above is only written by the save below.
        var link = Domain.Model.Identity.ExternalLogin.Entities.ExternalLogin.Create(
            user.Id, identity.Provider, identity.ProviderKey);

        if (link.IsFailure)
        {
            await DiscardAvatarAsync(profileSync.StoredAvatar, ct);
            return UserErrors.LoginFailed();
        }

        await unitOfWork.ExternalLoginCommandRepository.AddAsync(link.Data!, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        if (saveResult.IsFailure)
        {
            await DiscardAvatarAsync(profileSync.StoredAvatar, ct);
            return UserErrors.LoginFailed();
        }

        // A provisioned account is an account: it gets the ordinary-user role like every other one,
        // before the cookie reads the permissions that role resolves to.
        await unitOfWork.UserCommandRepository.EnsureDefaultRoleAsync(user.Id, ct);

        var grantResult = await unitOfWork.SaveAsync(ct);
        if (grantResult.IsFailure)
            return UserErrors.LoginFailed();

        return await AuthenticatedAsync(user, ct);
    }

    /// <summary>
    /// Signs in the local account that already holds the address Google verified, by attaching the
    /// provider link to it: the account keeps its number, its password, its roles and the profile
    /// details the person filled in, and the next sign-in resolves to it directly.
    /// </summary>
    /// <param name="user">The tracked account already using the address.</param>
    /// <param name="identity">The claims the provider released.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    private async Task<Result<AuthenticatedUserDto>> LinkAsync(
        User user,
        ExternalIdentityDto identity,
        CancellationToken ct)
    {
        // A deactivated account must not authenticate through a provider either.
        if (!user.IsActive)
            return UserErrors.InvalidCredentials();

        // The same profile step as a linked sign-in: a picture the provider published fills an empty
        // avatar, and a value the owner already chose is left alone.
        var profileSync = await EnsureProfileAsync(user, identity, ct);

        var link = Domain.Model.Identity.ExternalLogin.Entities.ExternalLogin.Create(
            user.Id, identity.Provider, identity.ProviderKey);

        if (link.IsFailure)
        {
            await DiscardAvatarAsync(profileSync.StoredAvatar, ct);
            return UserErrors.LoginFailed();
        }

        await unitOfWork.ExternalLoginCommandRepository.AddAsync(link.Data!, ct);

        user.RecordSuccessfulLogin(DateTime.UtcNow);

        if ((await unitOfWork.SaveAsync(ct)).IsFailure)
        {
            await DiscardAvatarAsync(profileSync.StoredAvatar, ct);
            logger.LogWarning("The provider link of account {UserId} could not be stored.", user.Id.Value);
            return UserErrors.LoginFailed();
        }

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
    /// <returns>What was staged: whether the next save carries a change, and the avatar file it wrote.</returns>
    private async Task<ProfileSync> EnsureProfileAsync(User user, ExternalIdentityDto identity, CancellationToken ct)
    {
        var birthDate = ProviderBirthDate(identity.BirthDate);
        var gender = ProviderGender(identity.Gender);
        string? storedAvatar = null;

        try
        {
            var profile = await unitOfWork.UserCommandRepository.GetTrackedProfileAsync(user.Id, ct);

            // An instructor image is already the face of this account: it is a picture chosen in the
            // panel, so the provider picture must not take its place.
            var instructorImage = (await unitOfWork.InstructorProfileCommandRepository
                .GetTrackedByUserIdAsync(user.Id, ct))?.ProfileImage;

            // The picture is downloaded and stored only when it is about to be written. An avatar the
            // owner uploaded - or one the owner deleted on purpose - is never replaced, and a file
            // stored for a row that keeps its own picture would leave one orphan behind on every
            // single sign-in.
            var providerAvatar = string.IsNullOrWhiteSpace(instructorImage) && WantsProviderAvatar(profile)
                ? await ProviderAvatarAsync(identity.Picture, ct)
                : null;

            storedAvatar = providerAvatar?.StoredPath;

            if (profile is null)
            {
                var created = UserProfile.Create(user.Id);
                if (created.IsFailure)
                {
                    await DiscardAvatarAsync(storedAvatar, ct);
                    return ProfileSync.Nothing;
                }

                profile = created.Data!;

                if (providerAvatar is not null)
                    profile.SetAvatar(providerAvatar.Value);
                else if (!string.IsNullOrWhiteSpace(instructorImage))
                    profile.SetAvatarByOwner(instructorImage);

                if (birthDate is not null || gender is not null)
                    profile.UpdatePersonal(birthDate, gender);

                await unitOfWork.UserCommandRepository.AddProfileAsync(profile, ct);
                return new ProfileSync(true, storedAvatar);
            }

            var changed = false;

            // An avatar the owner uploaded belongs to them, so it wins over the provider's. An
            // absolute URL is a provider picture stored before it was copied to this server, and
            // replacing it with the local copy is not an override: the owner never chose that value.
            if (providerAvatar is not null
                && !string.Equals(profile.Avatar, providerAvatar.Value, StringComparison.Ordinal))
            {
                changed |= profile.SetAvatar(providerAvatar.Value).IsSuccess;
            }
            // An account whose picture lives only on its instructor profile gets it here too, so both
            // pages show the same face; a picture the owner deleted stays deleted.
            else if (!profile.AvatarIsUserChoice
                && string.IsNullOrWhiteSpace(profile.Avatar)
                && !string.IsNullOrWhiteSpace(instructorImage))
            {
                changed |= profile.SetAvatarByOwner(instructorImage).IsSuccess;
            }

            // Same rule for the personal details: the provider only fills what is still blank.
            var nextBirthDate = profile.BirthDate ?? birthDate;
            var nextGender = profile.Gender ?? gender;

            if (nextBirthDate != profile.BirthDate || nextGender != profile.Gender)
                changed |= profile.UpdatePersonal(nextBirthDate, nextGender).IsSuccess;

            // A picture the row did not take must not stay on disk either.
            if (!changed)
                await DiscardAvatarAsync(storedAvatar, ct);

            return new ProfileSync(changed, changed ? storedAvatar : null);
        }
        catch (Exception ex)
        {
            // Profile details must never stand between the account and its sign-in.
            await DiscardAvatarAsync(storedAvatar, ct);

            logger.LogWarning(ex, "The provider details of account {UserId} could not be stored.", user.Id.Value);
            return ProfileSync.Nothing;
        }
    }

    /// <summary>
    /// Tells whether the provider picture may still become this account's avatar: a missing row and an
    /// empty avatar take it, and so does the provider URL an older sign-in stored, because copying it
    /// to this server is not an override of a choice the owner made. A row whose avatar was chosen or
    /// removed by the account itself takes nothing, which is what keeps a deleted picture deleted.
    /// </summary>
    /// <param name="profile">The tracked profile row, when the account has one.</param>
    private static bool WantsProviderAvatar(UserProfile? profile) =>
        profile is null ||
        (!profile.AvatarIsUserChoice &&
         (string.IsNullOrWhiteSpace(profile.Avatar) || IsProviderUrl(profile.Avatar)));

    /// <summary>
    /// Removes an avatar file this handler wrote that no row ended up pointing at, so a skipped or
    /// failed write never leaves a file behind.
    /// </summary>
    /// <param name="storedPath">The relative path of the written file, when one was written.</param>
    /// <param name="ct">A token to cancel the removal.</param>
    private async Task DiscardAvatarAsync(string? storedPath, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(storedPath))
            return;

        var deleted = await ProfileImageStore.DeleteAsync(storage, storedPath, ct);
        if (deleted.IsFailure)
            logger.LogWarning("The unused avatar file {AvatarPath} could not be removed.", storedPath);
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
    private async Task<ProviderAvatarValue?> ProviderAvatarAsync(string? picture, CancellationToken ct)
    {
        var url = ProviderAvatar(picture);
        if (url is null)
            return null;

        var image = await imageFetcher.FetchAsync(url, ct);
        if (image is null)
            return new ProviderAvatarValue(url, StoredPath: null);

        // An account without a picture of its own still answers with a letter picture; storing it
        // would put an avatar in the column that nobody ever chose. No avatar is better than that.
        if (image.IsGeneratedPlaceholder)
        {
            await image.Content.DisposeAsync();
            return null;
        }

        try
        {
            await using var content = image.Content;

            var stored = await ProfileImageStore.SaveAsync(
                storage,
                new ProfileAvatarUpload(content, image.FileName, image.ContentType, image.Length),
                ct);

            return stored.IsSuccess
                ? new ProviderAvatarValue(stored.Data!.RelativePath, stored.Data!.RelativePath)
                : new ProviderAvatarValue(url, StoredPath: null);
        }
        catch (Exception ex)
        {
            // A picture that cannot be processed keeps the provider URL, exactly like before.
            logger.LogWarning(ex, "The provider avatar could not be stored; the provider URL is kept.");
            return new ProviderAvatarValue(url, StoredPath: null);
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

        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) is false &&
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) is false)
        {
            return null;
        }

        // The generic silhouette Google publishes for a missing picture is not this person either.
        return value.Contains("/a/default-user", StringComparison.OrdinalIgnoreCase) ? null : value;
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

    /// <summary>
    /// What a profile sync staged for the next save.
    /// </summary>
    /// <param name="Changed">True when the profile row carries a change for the next save.</param>
    /// <param name="StoredAvatar">The avatar file written by the sync, so a save that fails can remove it.</param>
    private sealed record ProfileSync(bool Changed, string? StoredAvatar)
    {
        /// <summary>The result of a sync that staged nothing.</summary>
        public static ProfileSync Nothing { get; } = new(false, StoredAvatar: null);
    }

    /// <summary>
    /// The provider picture as it can be written into the avatar column, with the file stored for it.
    /// </summary>
    /// <param name="Value">The avatar value: a local relative path, or the provider URL when no copy could be made.</param>
    /// <param name="StoredPath">The relative path of the file written on this server, or null when the URL was kept.</param>
    private sealed record ProviderAvatarValue(string Value, string? StoredPath);
}

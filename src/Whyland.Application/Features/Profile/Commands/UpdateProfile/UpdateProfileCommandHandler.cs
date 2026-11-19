using Whyland.Application.Common.Abstractions.Storage;
using Whyland.Domain.Model.Identity.UserProfile.Errors;

namespace Whyland.Application.Features.Profile.Commands.UpdateProfile;

/// <summary>
/// Handles <see cref="UpdateProfileCommand"/> by checking the e-mail conflict, storing an optional new
/// avatar, writing the account and profile rows through their domain methods, and saving both in one
/// unit of work.
/// </summary>
/// <remarks>
/// The avatar file is written before the row is touched and removed again when anything later fails, so
/// a rejected edit never leaves an orphan behind and a replaced avatar never lingers on disk.
/// </remarks>
/// <param name="unitOfWork">The unit of work providing the tracked account and profile rows.</param>
/// <param name="imageStorageService">Stores and removes the optional avatar.</param>
/// <param name="logger">The logger used to record infrastructure failures behind the mask.</param>
public sealed class UpdateProfileCommandHandler(
    IUnitOfWork unitOfWork,
    IImageStorageService imageStorageService,
    ILogger<UpdateProfileCommandHandler> logger) : ICommandHandler<UpdateProfileCommand>
{
    /// <summary>
    /// Applies the new values, or returns an error when the account is missing, the e-mail belongs to
    /// someone else, the domain rejects a value, the avatar cannot be stored, or persistence fails.
    /// </summary>
    /// <param name="command">The values submitted in the edit-profile form.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A success result, or an error describing the failure.</returns>
    public async Task<Result> Handle(UpdateProfileCommand command, CancellationToken ct)
    {
        var user = await unitOfWork.UserCommandRepository.GetTrackedByIdAsync(command.UserId, ct);
        if (user is null)
            return UserErrors.NotFound(command.UserId);

        var email = string.IsNullOrWhiteSpace(command.Email) ? null : command.Email.Trim();

        // An address already owned by somebody else is refused rather than reassigned: it is a
        // recovery channel and a sign-in identifier.
        var emailOwner = email is null
            ? null
            : await unitOfWork.UserCommandRepository.GetTrackedByEmailAsync(email, ct);
        if (emailOwner is not null && emailOwner.Id != user.Id)
            return UserErrors.EmailTaken(email!);

        var profile = await unitOfWork.UserCommandRepository.GetTrackedProfileAsync(user.Id, ct);
        var previousAvatar = profile?.Avatar;

        // The instructor page of the same person shows the same face, so its image is reconciled in
        // this same write; the picture it held is collected here to be dropped with the old avatar.
        var instructor = await unitOfWork.InstructorProfileCommandRepository
            .GetTrackedByUserIdAsync(user.Id, ct);
        var previousInstructorImage = instructor?.ProfileImage;

        StoredImage? storedImage = null;
        if (command.Avatar is not null)
        {
            var saved = await ProfileImageStore.SaveAsync(imageStorageService, command.Avatar, ct);
            if (saved.IsFailure)
                return saved.Error;

            storedImage = saved.Data!;
        }

        try
        {
            // The phone is passed as it is stored: this form may not change the number, so the entity
            // rewrites the same one and only the name and e-mail move.
            var accountResult = user.UpdateProfile(
                command.FirstName, command.LastName, user.PhoneNumber, email, user.IsActive);

            if (accountResult.IsFailure)
            {
                await RemoveStoredAvatarAsync(storedImage, ct);
                return accountResult.Error;
            }

            if (profile is null)
            {
                var created = UserProfile.Create(user.Id);
                if (created.IsFailure)
                {
                    await RemoveStoredAvatarAsync(storedImage, ct);
                    return created.Error;
                }

                profile = created.Data!;
                await unitOfWork.UserCommandRepository.AddProfileAsync(profile, ct);
            }

            var personalResult = profile.UpdatePersonal(command.BirthDate, command.Gender);
            if (personalResult.IsFailure)
            {
                await RemoveStoredAvatarAsync(storedImage, ct);
                return personalResult.Error;
            }

            // No upload and no removal request leaves the current avatar exactly as it is.
            var avatarChosen = storedImage is not null || command.RemoveAvatar;
            var nextAvatar = storedImage is not null
                ? storedImage.RelativePath
                : command.RemoveAvatar ? null : profile.Avatar;

            // A picture the account picked - or deleted - is its own decision, recorded with the value
            // so the provider picture of a later Google sign-in never takes its place.
            var avatarResult = avatarChosen
                ? profile.SetAvatarByOwner(nextAvatar)
                : profile.SetAvatar(nextAvatar);
            if (avatarResult.IsFailure)
            {
                await RemoveStoredAvatarAsync(storedImage, ct);
                return avatarResult.Error;
            }

            if (avatarChosen && instructor is not null)
            {
                var synced = instructor.SetProfileImage(profile.Avatar);
                if (synced.IsFailure)
                {
                    await RemoveStoredAvatarAsync(storedImage, ct);
                    return synced.Error;
                }
            }

            var saveResult = await unitOfWork.SaveAsync(ct);
            if (saveResult.IsFailure)
            {
                await RemoveStoredAvatarAsync(storedImage, ct);
                return UserProfileErrors.UpdateFailed();
            }

            // Both rows now point at the new file, so neither old picture is needed any more.
            if (avatarChosen)
            {
                await DeleteReplacedAsync(previousAvatar, profile.Avatar, previousInstructorImage, ct);
                await DeleteReplacedAsync(previousInstructorImage, profile.Avatar, previousAvatar, ct);
            }

            return Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Updating the profile of account {UserId} failed.", user.Id.Value);

            await RemoveStoredAvatarAsync(storedImage, ct);
            return UserProfileErrors.UpdateFailed();
        }
    }

    /// <summary>
    /// Removes a picture an edit replaced, unless it is what either column still points at. A value
    /// that is still in use - the same file was written to both columns by an earlier sync - has to
    /// stay on disk, or the surviving row would show a broken image.
    /// </summary>
    /// <param name="path">The replaced path, when there was one.</param>
    /// <param name="current">The value both rows hold now.</param>
    /// <param name="alsoQuoted">The other replaced path, which is spared as well when it matches.</param>
    /// <param name="ct">A token to cancel the removal.</param>
    private async Task DeleteReplacedAsync(
        string? path,
        string? current,
        string? alsoQuoted,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(path) ||
            string.Equals(path, current, StringComparison.Ordinal) ||
            string.Equals(path, alsoQuoted, StringComparison.Ordinal))
            return;

        var deleted = await ProfileImageStore.DeleteStoredAsync(imageStorageService, path, ct);
        if (deleted.IsFailure)
            logger.LogWarning("The replaced avatar '{AvatarPath}' could not be removed.", path);
    }

    /// <summary>Removes a freshly stored avatar after the edit was rejected.</summary>
    /// <param name="storedImage">The image that was just written, when one was.</param>
    /// <param name="ct">A token to cancel the removal.</param>
    private async Task RemoveStoredAvatarAsync(StoredImage? storedImage, CancellationToken ct)
    {
        if (storedImage is null)
            return;

        await ProfileImageStore.DeleteAsync(imageStorageService, storedImage.RelativePath, ct);
    }
}

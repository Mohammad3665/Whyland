using Whyland.Application.Features.Profile;
using Whyland.Domain.Model.Identity.InstructorProfile.Errors;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Application.Features.Admin.InstructorProfiles.Commands.Update;

/// <summary>Updates a tracked instructor profile, stores a replacement image or clears the current one, and keeps old files from accumulating after a successful save.</summary>
public sealed class UpdateInstructorProfileCommandHandler(
    IUnitOfWork unitOfWork,
    IImageStorageService imageStorageService,
    ILogger<UpdateInstructorProfileCommandHandler> logger) : ICommandHandler<UpdateInstructorProfileCommand>
{
    /// <summary>Handles <see cref="UpdateInstructorProfileCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(UpdateInstructorProfileCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.InstructorProfileCommandRepository;

        var profile = await repository.GetTrackedByIdAsync(command.Id, ct);
        if (profile is null)
            return InstructorProfileErrors.NotFound(command.Id);

        var updated = profile.Update(
            command.Bio,
            command.Biography,
            command.Specialization,
            InstructorProfileInputNormalizer.Url(command.Website),
            InstructorProfileInputNormalizer.Url(command.LinkedIn),
            InstructorProfileInputNormalizer.Url(command.Instagram),
            InstructorProfileInputNormalizer.Digits(command.ShebaNumber, stripIrPrefix: true),
            InstructorProfileInputNormalizer.Digits(command.BankAccountNumber));

        if (updated.IsFailure)
            return updated.Error;

        var oldImage = profile.ProfileImage;
        StoredImage? newImage = null;
        var imageChanged = command.Image is not null || command.RemoveImage;

        if (command.Image is not null)
        {
            var saved = await InstructorProfileImageStore.SaveAsync(imageStorageService, command.Image, ct);
            if (saved.IsFailure)
                return saved.Error;

            newImage = saved.Data!;

            var imageSet = profile.SetProfileImage(newImage.RelativePath);
            if (imageSet.IsFailure)
            {
                await InstructorProfileImageStore.DeleteAsync(imageStorageService, newImage.RelativePath, ct);
                return imageSet.Error;
            }
        }
        else if (command.RemoveImage)
        {
            var cleared = profile.SetProfileImage(null);
            if (cleared.IsFailure)
                return cleared.Error;
        }

        UserProfileEntity? owner = null;
        string? oldOwnerAvatar = null;

        if (imageChanged)
        {
            // The account carries the same picture, and the choice is recorded on it so a provider
            // sign-in never puts the picture of a Google account in its place.
            owner = await unitOfWork.UserCommandRepository.GetTrackedProfileAsync(profile.UserId, ct);
            if (owner is null)
            {
                var ownerCreated = UserProfileEntity.Create(profile.UserId);
                if (ownerCreated.IsFailure)
                {
                    await InstructorProfileImageStore.DeleteAsync(imageStorageService, newImage?.RelativePath, ct);
                    return ownerCreated.Error;
                }

                owner = ownerCreated.Data!;
                await unitOfWork.UserCommandRepository.AddProfileAsync(owner, ct);
            }

            oldOwnerAvatar = owner.Avatar;

            var avatarSet = owner.SetAvatarByOwner(profile.ProfileImage);
            if (avatarSet.IsFailure)
            {
                await InstructorProfileImageStore.DeleteAsync(imageStorageService, newImage?.RelativePath, ct);
                return avatarSet.Error;
            }
        }

        var saveResult = await unitOfWork.SaveAsync(ct);
        if (saveResult.IsFailure)
        {
            await InstructorProfileImageStore.DeleteAsync(imageStorageService, newImage?.RelativePath, ct);
            return InstructorProfileErrors.UpdateFailed();
        }

        if (imageChanged)
        {
            await DeleteReplacedAsync(oldImage, profile.ProfileImage, oldOwnerAvatar, ct);
            await DeleteReplacedAsync(oldOwnerAvatar, profile.ProfileImage, oldImage, ct);
        }

        return Result.Success();
    }

    /// <summary>Removes a picture the update replaced, unless it is the one both rows point at now. The two columns may hold the same path, and a file still in use must stay on disk.</summary>
    /// <param name="path">The replaced path, when there was one.</param>
    /// <param name="current">The value both rows hold now.</param>
    /// <param name="alsoQuoted">The other replaced path, spared as well when it matches.</param>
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
            logger.LogWarning("The old instructor image '{Path}' could not be deleted.", path);
    }
}

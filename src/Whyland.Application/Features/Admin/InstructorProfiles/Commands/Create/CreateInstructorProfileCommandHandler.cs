using Whyland.Application.Features.Profile;
using Whyland.Domain.Model.Identity.InstructorProfile.Errors;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Application.Features.Admin.InstructorProfiles.Commands.Create;

/// <summary>Creates an instructor profile after checking the account, storing the optional image and persisting the aggregate.</summary>
public sealed class CreateInstructorProfileCommandHandler(
    IUnitOfWork unitOfWork,
    IImageStorageService imageStorageService,
    ILogger<CreateInstructorProfileCommandHandler> logger)
    : ICommandHandler<CreateInstructorProfileCommand, InstructorProfileId>
{
    /// <summary>Handles <see cref="CreateInstructorProfileCommand"/>.</summary>
    /// <param name="command">The request to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the instructor profile id, or the reason the operation failed.</returns>
    public async Task<Result<InstructorProfileId>> Handle(
        CreateInstructorProfileCommand command,
        CancellationToken ct)
    {
        var user = await unitOfWork.UserCommandRepository.GetTrackedByIdAsync(command.UserId, ct);
        if (user is null)
            return InstructorProfileErrors.UserNotFound(command.UserId);

        if (!user.IsActive)
            return InstructorProfileErrors.UserInactive(command.UserId);

        var existing = await unitOfWork.InstructorProfileCommandRepository
            .GetTrackedByUserIdAsync(command.UserId, ct);
        if (existing is not null)
            return InstructorProfileErrors.AlreadyExists(command.UserId);

        var created = InstructorProfile.Create(
            UserId.From(command.UserId.Value),
            command.Bio,
            command.Biography,
            command.Specialization,
            InstructorProfileInputNormalizer.Url(command.Website),
            InstructorProfileInputNormalizer.Url(command.LinkedIn),
            InstructorProfileInputNormalizer.Url(command.Instagram),
            InstructorProfileInputNormalizer.Digits(command.ShebaNumber, stripIrPrefix: true),
            InstructorProfileInputNormalizer.Digits(command.BankAccountNumber));

        if (created.IsFailure)
            return created.Error;

        var profile = created.Data!;
        StoredImage? storedImage = null;
        string? previousOwnerAvatar = null;

        if (command.Image is not null)
        {
            var saved = await InstructorProfileImageStore.SaveAsync(imageStorageService, command.Image, ct);
            if (saved.IsFailure)
                return saved.Error;

            storedImage = saved.Data!;

            var imageSet = profile.SetProfileImage(storedImage.RelativePath);
            if (imageSet.IsFailure)
            {
                await InstructorProfileImageStore.DeleteAsync(imageStorageService, storedImage.RelativePath, ct);
                return imageSet.Error;
            }

            // The account shows the same picture: the profile page and the instructor page are one
            // face, and the account's own choice is what both rows record.
            var owner = await unitOfWork.UserCommandRepository.GetTrackedProfileAsync(user.Id, ct);
            if (owner is null)
            {
                var ownerCreated = UserProfileEntity.Create(user.Id);
                if (ownerCreated.IsFailure)
                {
                    await InstructorProfileImageStore.DeleteAsync(imageStorageService, storedImage.RelativePath, ct);
                    return ownerCreated.Error;
                }

                owner = ownerCreated.Data!;
                await unitOfWork.UserCommandRepository.AddProfileAsync(owner, ct);
            }

            previousOwnerAvatar = owner.Avatar;

            var avatarSet = owner.SetAvatarByOwner(storedImage.RelativePath);
            if (avatarSet.IsFailure)
            {
                await InstructorProfileImageStore.DeleteAsync(imageStorageService, storedImage.RelativePath, ct);
                return avatarSet.Error;
            }
        }

        try
        {
            await unitOfWork.InstructorProfileCommandRepository.AddAsync(profile, ct);

            var saveResult = await unitOfWork.SaveAsync(ct);
            if (saveResult.IsFailure)
            {
                await InstructorProfileImageStore.DeleteAsync(imageStorageService, storedImage?.RelativePath, ct);
                return InstructorProfileErrors.CreateFailed();
            }

            // Both rows point at the new file now, so the account's previous picture is unused.
            if (previousOwnerAvatar is not null &&
                !string.Equals(previousOwnerAvatar, storedImage?.RelativePath, StringComparison.Ordinal))
            {
                await ProfileImageStore.DeleteStoredAsync(imageStorageService, previousOwnerAvatar, ct);
            }

            return profile.Id;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Creating instructor profile for user {UserId} failed.", command.UserId);

            await InstructorProfileImageStore.DeleteAsync(imageStorageService, storedImage?.RelativePath, ct);
            return InstructorProfileErrors.CreateFailed();
        }
    }
}

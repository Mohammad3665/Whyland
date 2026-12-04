namespace Whyland.Application.Features.Auth.Password.ChangePassword;

/// <summary>Handles <see cref="ChangePasswordCommand"/>: replaces a password that already exists.</summary>
/// <param name="unitOfWork">Provides the tracked user row.</param>
/// <param name="passwordHasher">Hashes the new password and verifies the old one.</param>
public sealed class ChangePasswordCommandHandler(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher
) : ICommandHandler<ChangePasswordCommand>
{
    /// <summary>Verifies the stored password and replaces it with the new one.</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(ChangePasswordCommand command, CancellationToken ct)
    {
        var user = await unitOfWork.UserCommandRepository.GetTrackedByIdAsync(command.UserId, ct);
        if (user is null)
            return UserErrors.InvalidCredentials();

        // Nothing to prove and nothing to replace: this account belongs to the other flow.
        if (string.IsNullOrWhiteSpace(user.PasswordHash))
            return UserErrors.PasswordNotSet();

        if (!passwordHasher.Verify(command.CurrentPassword, user.PasswordHash))
            return UserErrors.WrongPassword();

        // Storing the new password also clears any lockout the old one may have accumulated.
        user.SetPassword(passwordHasher.Hash(command.NewPassword));

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? UserErrors.LoginFailed() : Result.Success();
    }
}

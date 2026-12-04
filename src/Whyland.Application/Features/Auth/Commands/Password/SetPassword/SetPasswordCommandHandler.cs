namespace Whyland.Application.Features.Auth.Password.SetPassword;

/// <summary>Handles <see cref="SetPasswordCommand"/>: gives an account its first password.</summary>
/// <param name="unitOfWork">Provides the tracked user row and the OTP lookups.</param>
/// <param name="passwordHasher">Hashes the new password and verifies the SMS code.</param>
public sealed class SetPasswordCommandHandler(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher
) : ICommandHandler<SetPasswordCommand>
{
    /// <summary>Binds the missing phone number and stores the first password hash.</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(SetPasswordCommand command, CancellationToken ct)
    {
        var user = await unitOfWork.UserCommandRepository.GetTrackedByIdAsync(command.UserId, ct);
        if (user is null)
            return UserErrors.InvalidCredentials();

        // Wrong page for an account that already has a password: that form demands the old one.
        if (!string.IsNullOrWhiteSpace(user.PasswordHash))
            return UserErrors.AlreadyHasPassword();

        // The phone number the account is missing is attached here, because a password without a
        // verified recovery channel could never be reset.
        var bindResult = await PhoneBinder.BindAsync(
            unitOfWork, passwordHasher, user, command.PhoneNumber, command.Code, ct);

        if (bindResult.IsFailure)
            return bindResult;

        // A first password cannot have accumulated a lockout, but clearing it keeps the write honest.
        user.SetPassword(passwordHasher.Hash(command.NewPassword));

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? UserErrors.LoginFailed() : Result.Success();
    }
}

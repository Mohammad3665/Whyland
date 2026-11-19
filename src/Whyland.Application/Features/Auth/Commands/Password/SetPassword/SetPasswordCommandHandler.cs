namespace Whyland.Application.Features.Auth.Password.SetPassword;

/// <summary>
/// Handles <see cref="SetPasswordCommand"/> (s13.2.3): gives an account its first password.
/// <para>
/// The request is already authenticated, so there is no old password to prove — instead the account
/// must not have one at all. Replacing an existing password is the job of
/// <c>ChangePasswordCommand</c>; the two responsibilities stay separate.
/// </para>
/// <para>
/// A Google-provisioned account has no phone number, and one is required before a password exists:
/// without a verified number a forgotten password could never be recovered. The number is bound with
/// a code of the <see cref="OtpPurpose.PhoneBinding"/> purpose through <see cref="PhoneBinder"/>, so
/// a login code cannot be replayed here (s5.4).
/// </para>
/// </summary>
/// <param name="unitOfWork">Provides the tracked user row and the OTP lookups.</param>
/// <param name="passwordHasher">Hashes the new password and verifies the SMS code.</param>
public sealed class SetPasswordCommandHandler(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher
) : ICommandHandler<SetPasswordCommand>
{
    /// <summary>Binds the missing phone number and stores the first password hash.</summary>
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

namespace Whyland.Application.Features.Auth.Password.ForgotPassword;

/// <summary>Handles <see cref="ForgotPasswordConfirmCommand"/>.</summary>
/// <param name="unitOfWork">Provides the tracked user and OTP rows.</param>
/// <param name="passwordHasher">Verifies the code and hashes the new password.</param>
public sealed class ForgotPasswordConfirmCommandHandler(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher
) : ICommandHandler<ForgotPasswordConfirmCommand>
{
    /// <summary>Verifies the recovery code and stores the new password.</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(ForgotPasswordConfirmCommand command, CancellationToken ct)
    {
        var phone = PhoneNormalizer.Normalize(command.PhoneNumber);

        var otp = await unitOfWork.OtpRequestCommandRepository.GetLatestUsableAsync(
            phone, OtpPurpose.PasswordReset, ct);

        // One generic failure for missing / used / expired (anti-enumeration).
        if (otp is null || otp.IsUsed || otp.ExpiresAt <= DateTime.UtcNow)
            return UserErrors.InvalidOtp();

        if (!passwordHasher.Verify(command.Code, otp.CodeHash))
        {
            otp.RegisterFailedAttempt();

            await unitOfWork.SaveAsync(ct);
            return UserErrors.InvalidOtp();
        }

        otp.MarkUsed();

        var user = await unitOfWork.UserCommandRepository.GetTrackedByPhoneAsync(phone, ct);

        // The account was removed or deactivated while the code was in flight.
        if (user is null || !user.IsActive)
        {
            await unitOfWork.SaveAsync(ct);
            return UserErrors.InvalidOtp();
        }

        user.SetPassword(passwordHasher.Hash(command.NewPassword));

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? UserErrors.LoginFailed() : Result.Success();
    }
}

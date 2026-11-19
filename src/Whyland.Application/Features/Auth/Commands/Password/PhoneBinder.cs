namespace Whyland.Application.Features.Auth.Password;

/// <summary>
/// Attaches a phone number to a signed-in account once an SMS code of the
/// <see cref="OtpPurpose.PhoneBinding"/> purpose proves the number belongs to it (s5.4).
/// <para>
/// Both flows that bind a number — storing the first password, and proving the number on its own
/// from the profile page — go through this one implementation, so the rules cannot drift apart.
/// </para>
/// </summary>
internal static class PhoneBinder
{
    /// <summary>
    /// Proves <paramref name="phoneNumber"/> with <paramref name="code"/> and stores it on
    /// <paramref name="user"/>. Nothing is saved here: the caller's save is what writes the binding.
    /// </summary>
    /// <param name="unitOfWork">Provides the OTP row and the other accounts' numbers.</param>
    /// <param name="passwordHasher">Verifies the code against its stored hash.</param>
    /// <param name="user">The tracked account the number is attached to.</param>
    /// <param name="phoneNumber">The number as typed, in any Persian/international spelling.</param>
    /// <param name="code">The six-digit code, already reduced to Latin digits by the web layer.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    public static async Task<Result> BindAsync(
        IUnitOfWork unitOfWork,
        IPasswordHashService passwordHasher,
        User user,
        string? phoneNumber,
        string? code,
        CancellationToken ct)
    {
        // A number that is already bound is left alone: it can never be swapped through these forms,
        // precisely so it cannot silently become the recovery channel of a different account.
        if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
            return Result.Success();

        if (string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrWhiteSpace(code))
            return UserErrors.PhoneRequired();

        var phone = PhoneNormalizer.Normalize(phoneNumber);
        var otp = await unitOfWork.OtpRequestCommandRepository.GetLatestUsableAsync(
            phone, OtpPurpose.PhoneBinding, ct);

        // One generic failure for missing / used / expired / exhausted, as on the login step.
        if (otp is null || otp.IsUsed || otp.ExpiresAt <= DateTime.UtcNow)
            return UserErrors.InvalidOtp();

        if (!passwordHasher.Verify(code, otp.CodeHash))
        {
            otp.RegisterFailedAttempt();

            await unitOfWork.SaveAsync(ct);
            return UserErrors.InvalidOtp();
        }

        var owner = await unitOfWork.UserQueryRepository.GetByPhoneAsync(phone, ct);
        if (owner is not null && owner.Id != user.Id)
            return UserErrors.PhoneTaken(phone);

        // Correct code: burn it so it can never be replayed, then store the verified number.
        otp.MarkUsed();
        user.BindPhoneNumber(phone);

        return Result.Success();
    }
}

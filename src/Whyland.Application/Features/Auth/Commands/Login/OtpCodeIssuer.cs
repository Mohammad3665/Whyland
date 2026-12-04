namespace Whyland.Application.Features.Auth.Otp;

/// <summary>Issues and sends a one-time code of a given purpose.</summary>
internal static class OtpCodeIssuer
{
    /// <summary>Sends a fresh code for <paramref name="phoneNumber"/> under <paramref name="purpose"/>, or returns the cooldown/send failure. The plaintext code is never logged or persisted.</summary>
    /// <param name="unitOfWork">The unit of work.</param>
    /// <param name="codeGenerator">The code generator.</param>
    /// <param name="sms">The sms.</param>
    /// <param name="passwordHasher">The password hasher.</param>
    /// <param name="options">The authentication options.</param>
    /// <param name="phoneNumber">The phone number.</param>
    /// <param name="purpose">The purpose.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    internal static async Task<Result> SendAsync(
        IUnitOfWork unitOfWork,
        ICodeGeneratorService codeGenerator,
        ISmsService sms,
        IPasswordHashService passwordHasher,
        IOptions<AuthOptions> options,
        string phoneNumber,
        OtpPurpose purpose,
        CancellationToken ct)
    {
        var opts = options.Value;
        var phone = PhoneNormalizer.Normalize(phoneNumber);

        // Throttle on the newest row of this purpose, used or not, so an invalidated code cannot
        // reset the cooldown — and a binding code never blocks a login code for the same number.
        var last = await unitOfWork.OtpRequestCommandRepository.GetLatestAsync(phone, purpose, ct);
        if (last is not null
            && (DateTime.UtcNow - last.CreatedAt).TotalSeconds < opts.OtpResendCooldownSeconds)
        {
            return UserErrors.OtpCooldown();
        }

        var code = codeGenerator.Generate();
        var request = OtpRequest.Create(
            phone,
            passwordHasher.Hash(code),
            opts.OtpMaxAttempts,
            DateTime.UtcNow.AddMinutes(opts.OtpExpiryMinutes),
            purpose);

        await unitOfWork.OtpRequestCommandRepository.AddAsync(request, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        if (saveResult.IsFailure)
            return UserErrors.LoginFailed();

        var sent = await sms.SendTemplateAsync(
            phone,
            opts.OtpSmsTemplateCode,
            new Dictionary<string, object?>
            {
                ["code"] = code,
                ["expirationMinutes"] = opts.OtpExpiryMinutes,
            },
            ct);

        if (!sent.Success)
        {
            // Fail closed: a code the user may never have received must not authenticate.
            // An indeterminate delivery can still mean the SMS arrived, but the sender cannot
            // prove it, so the row is burned and the user requests a fresh code.
            request.MarkUsed();
            await unitOfWork.SaveAsync(ct);

            return SystemErrors.SmsNotSent();
        }

        return Result.Success();
    }
}

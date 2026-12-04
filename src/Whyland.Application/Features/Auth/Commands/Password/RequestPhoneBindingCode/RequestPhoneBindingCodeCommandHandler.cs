using Whyland.Application.Features.Auth.Otp;

namespace Whyland.Application.Features.Auth.Password.RequestPhoneBindingCode;

/// <summary>Handles <see cref="RequestPhoneBindingCodeCommand"/>: sends a code of the <see cref="OtpPurpose.PhoneBinding"/> purpose, which a login code can never be mistaken for.</summary>
/// <param name="unitOfWork">Reads the account and the other phone numbers.</param>
/// <param name="codeGenerator">Generates the random numeric code.</param>
/// <param name="sms">Sends the code to the user.</param>
/// <param name="passwordHasher">Hashes the code so only the hash is stored.</param>
/// <param name="options">OTP configuration.</param>
public sealed class RequestPhoneBindingCodeCommandHandler(
    IUnitOfWork unitOfWork,
    ICodeGeneratorService codeGenerator,
    ISmsService sms,
    IPasswordHashService passwordHasher,
    IOptions<AuthOptions> options
) : ICommandHandler<RequestPhoneBindingCodeCommand>
{
    /// <summary>Issues and sends the binding code, or explains why it cannot be sent.</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(RequestPhoneBindingCodeCommand command, CancellationToken ct)
    {
        var user = await unitOfWork.UserCommandRepository.GetTrackedByIdAsync(command.UserId, ct);
        if (user is null)
            return UserErrors.InvalidCredentials();

        if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
            return UserErrors.PhoneAlreadySet();

        var phone = PhoneNormalizer.Normalize(command.PhoneNumber);

        var owner = await unitOfWork.UserQueryRepository.GetByPhoneAsync(phone, ct);
        if (owner is not null)
            return UserErrors.PhoneTaken(phone);

        return await OtpCodeIssuer.SendAsync(
            unitOfWork, codeGenerator, sms, passwordHasher, options,
            phone, OtpPurpose.PhoneBinding, ct);
    }
}

using Whyland.Application.Features.Auth.Login.VerifyLoginCode;

using System.Diagnostics;
using Whyland.Application.Common.Observability;

namespace Whyland.Application.Features.Auth.Commands.Login.VerifyLoginCode;

/// <summary>Handles <see cref="VerifyLoginCodeCommand"/>: validates the code against the stored hash, enforces expiry and attempt limits, and marks the code used.</summary>
/// <param name="unitOfWork">Provides OTP and User persistence.</param>
/// <param name="passwordHasher">Verifies the code against its stored hash.</param>
/// <param name="tickets">Issues the registration ticket for newly-seen phones.</param>
public sealed class VerifyLoginCodeCommandHandler(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher,
    IRegistrationTicketService tickets
) : ICommandHandler<VerifyLoginCodeCommand, VerifyLoginResultDto>
{
    /// <summary>Verifies the login code and returns either the signed-in user or a registration ticket.</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the verify login result, or the reason the operation failed.</returns>
    public async Task<Result<VerifyLoginResultDto>> Handle(VerifyLoginCodeCommand command, CancellationToken ct)
    {
        // One span per sign-in attempt: the trace then shows whether the code was rejected before
        // any account was resolved, and links the outcome to the rest of the request.
        using var activity = WhylandTelemetry.Auth.StartActivity("auth.login.verify");

        // Normalized, not merely trimmed: the code row was stored under the canonical spelling, so
        // a Persian-digit retry would otherwise read as an unknown number.
        var phone = PhoneNormalizer.Normalize(command.PhoneNumber);
        var otp = await unitOfWork.OtpRequestCommandRepository.GetLatestUsableAsync(
            phone, OtpPurpose.Login, ct);

        // One generic failure for missing / used / expired / exhausted (anti-enumeration).
        if (otp is null || otp.IsUsed || otp.ExpiresAt <= DateTime.UtcNow)
            return UserErrors.InvalidOtp();

        // Wrong code: burn one attempt, then persist.
        if (!passwordHasher.Verify(command.Code, otp.CodeHash))
        {
            otp.RegisterFailedAttempt();

            await unitOfWork.SaveAsync(ct);
            return UserErrors.InvalidOtp();
        }

        // Correct code: burn it so it can never be replayed.
        otp.MarkUsed();
        await unitOfWork.SaveAsync(ct);

        var user = await unitOfWork.UserQueryRepository.GetByPhoneAsync(phone, ct);

        // Existing but deactivated account must never authenticate.
        if (user is not null && !user.IsActive)
            return UserErrors.InvalidOtp();

        // Existing account → stamp login time and return the identity for the cookie.
        if (user is not null)
        {
            unitOfWork.UserCommandRepository.TouchLastLogin(user);
            await unitOfWork.SaveAsync(ct);

            var permissions = await unitOfWork.UserQueryRepository.GetPermissionKeysAsync(user.Id, ct);
            var authenticated = new AuthenticatedUserDto(
            user.Id.Value,
                $"{user.FirstName} {user.LastName}".Trim(),
                permissions
            );

            activity?.SetTag("auth.method", "otp");
            WhylandTelemetry.LoginSucceeded("otp");

            return new VerifyLoginResultDto(authenticated, null);
        }

        // New phone → hand back a short-lived ticket for the registration step.
        var ticket = tickets.Issue(phone);
        return new VerifyLoginResultDto(null, ticket);
    }
}

using Whyland.Application.Features.Auth.Registration.CompleteRegistration;

using System.Diagnostics;
using Whyland.Application.Common.Observability;

namespace Whyland.Application.Features.Auth.Commands.Registration.CompleteRegistration;

/// <summary>Handles <see cref="CompleteRegistrationCommand"/>: consumes the single-use registration ticket (proving the phone was verified), creates the account, optionally stores a hashed password, and returns the identity for the web layer to issue a cookie.</summary>
/// <param name="unitOfWork">Provides User persistence.</param>
/// <param name="passwordHasher">Hashes the optional password (never stored in plaintext).</param>
/// <param name="tickets">Consumes the single-use registration ticket.</param>
public sealed class CompleteRegistrationCommandHandler(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher,
    IRegistrationTicketService tickets
) : ICommandHandler<CompleteRegistrationCommand, AuthenticatedUserDto>
{
    /// <summary>Creates the account from a valid ticket and returns the authenticated user, or an error.</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result holding the authenticated user, or the reason the operation failed.</returns>
    public async Task<Result<AuthenticatedUserDto>> Handle(CompleteRegistrationCommand command, CancellationToken ct)
    {
        using var activity = WhylandTelemetry.Auth.StartActivity("auth.registration.complete");

        // The ticket proves the phone was verified in the prior step; it is burned here.
        var phone = tickets.Consume(command.Ticket);
        if (phone is null)
            return UserErrors.InvalidTicket();

        // Guard against a race: the account may have been created since the ticket was issued.
        var existing = await unitOfWork.UserQueryRepository.GetByPhoneAsync(phone, ct);
        if (existing is not null)
            return UserErrors.RegistrationConflict();

        // A password is stored only when the user chose one; otherwise OTP-only.
        // The entity trims the names and enforces the column sizes, so they are passed as typed.
        var created = User.Create(
            command.FirstName,
            command.LastName,
            phoneNumber: phone,
            passwordHash: string.IsNullOrWhiteSpace(command.Password)
                ? null
                : passwordHasher.Hash(command.Password));

        if (created.IsFailure)
            return created.Error;

        var user = created.Data!;
        user.RecordSuccessfulLogin(DateTime.UtcNow);

        await unitOfWork.UserCommandRepository.AddAsync(user, ct);

        var saveResult = await unitOfWork.SaveAsync(ct);
        if (saveResult.IsFailure)
            return UserErrors.LoginFailed();

        // The account exists now, so its identifier can carry the ordinary-user role. Every
        // registration ends with it — an account with no role at all could not use the site.
        await unitOfWork.UserCommandRepository.EnsureDefaultRoleAsync(user.Id, ct);

        var grantResult = await unitOfWork.SaveAsync(ct);
        if (grantResult.IsFailure)
            return UserErrors.LoginFailed();

        // A freshly-registered public user holds no admin permissions; the cookie is still issued.
        var permissions = await unitOfWork.UserQueryRepository.GetPermissionKeysAsync(user.Id, ct);

        WhylandTelemetry.RegistrationCompleted();

        return new AuthenticatedUserDto(
            user.Id.Value,
            $"{user.FirstName} {user.LastName}".Trim(),
            permissions
        );
    }
}

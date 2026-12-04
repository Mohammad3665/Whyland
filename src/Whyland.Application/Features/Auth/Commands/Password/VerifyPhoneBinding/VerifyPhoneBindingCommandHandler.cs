namespace Whyland.Application.Features.Auth.Password.VerifyPhoneBinding;

/// <summary>Handles <see cref="VerifyPhoneBindingCommand"/>: the number is bound once its code of the <see cref="OtpPurpose.PhoneBinding"/> purpose verifies, and nothing else about the account changes.</summary>
/// <param name="unitOfWork">Provides the tracked user row and the OTP lookups.</param>
/// <param name="passwordHasher">Verifies the SMS code against its stored hash.</param>
public sealed class VerifyPhoneBindingCommandHandler(
    IUnitOfWork unitOfWork,
    IPasswordHashService passwordHasher
) : ICommandHandler<VerifyPhoneBindingCommand>
{
    /// <summary>Binds the proved number, or explains why it cannot be bound.</summary>
    /// <param name="command">The command to handle.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A successful result, or the reason the operation failed.</returns>
    public async Task<Result> Handle(VerifyPhoneBindingCommand command, CancellationToken ct)
    {
        var user = await unitOfWork.UserCommandRepository.GetTrackedByIdAsync(command.UserId, ct);
        if (user is null)
            return UserErrors.InvalidCredentials();

        // The page only offers this while the account has no number; a second one is never swapped in.
        if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
            return UserErrors.PhoneAlreadySet();

        var bindResult = await PhoneBinder.BindAsync(
            unitOfWork, passwordHasher, user, command.PhoneNumber, command.Code, ct);

        if (bindResult.IsFailure)
            return bindResult;

        var saveResult = await unitOfWork.SaveAsync(ct);
        return saveResult.IsFailure ? UserErrors.LoginFailed() : Result.Success();
    }
}

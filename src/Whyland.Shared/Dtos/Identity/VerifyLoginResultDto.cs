namespace Whyland.Shared.Dtos.Identity;

/// <summary>The outcome of verifying a login code.</summary>
/// <param name="User">The authenticated user when the phone already belongs to an account; otherwise null.</param>
/// <param name="RegistrationTicket">A single-use ticket proving the phone was verified, for new accounts only.</param>
public sealed record VerifyLoginResultDto(
    AuthenticatedUserDto? User,
    string? RegistrationTicket
)
{
    /// <summary>True when the verified phone has no account yet and registration must be completed.</summary>
    public bool RequiresRegistration => User is null;
}

namespace Whyland.Shared.Dtos.Identity;

/// <summary>
/// The identity an external provider (Google) proved, before any local account is involved (s5.4).
/// </summary>
/// <param name="Provider">Authentication scheme name, e.g. "Google".</param>
/// <param name="ProviderKey">The provider's stable subject id for this person.</param>
/// <param name="Email">Email claim when the provider released one; never a verification proof on its own.</param>
/// <param name="EmailVerified">Whether the provider states the address belongs to this person.</param>
/// <param name="FirstName">Given name claim, may be empty.</param>
/// <param name="LastName">Family name claim, may be empty.</param>
/// <param name="Picture">Public URL of the provider's profile picture, when it released one.</param>
/// <param name="BirthDate">Birthday the provider published, when it released one.</param>
/// <param name="Gender">Gender the provider published, e.g. "male"; null when it released none.</param>
public sealed record ExternalIdentityDto(
    string Provider,
    string ProviderKey,
    string? Email,
    bool EmailVerified,
    string FirstName,
    string LastName,
    string? Picture,
    DateOnly? BirthDate = null,
    string? Gender = null);

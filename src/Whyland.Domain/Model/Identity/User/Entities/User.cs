using Whyland.Domain.Model.Authorization.Common.Constants;
using Whyland.Domain.Model.Authorization.Permission.Entities;
using Whyland.Domain.Model.Authorization.Role.Entities;
using Whyland.Domain.Model.Authorization.RolePermission.Entities;
using Whyland.Domain.Model.Authorization.UserRole.Entities;
using Whyland.Domain.Model.Identity.ExternalLogin.Errors;
using Whyland.Domain.Model.Identity.User.Errors;
using Whyland.Shared.Results;

using InstructorProfileEntity = Whyland.Domain.Model.Identity.InstructorProfile.Entities.InstructorProfile;
using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Domain.Model.Identity.User.Entities;

/// <summary>The authentication-centric user. Passwords must never be stored in plaintext; only a hash is kept (optional for external-login-only accounts).</summary>
public class User : BaseEntity<UserId>
{
    #region Limits

    // Every column length is declared once on the entity that owns the column, so the
    // EF mapping, the request validators and the domain rules all read the same number.
    // Changing a size means editing one line here.

    /// <summary>Maximum allowed length of <see cref="Email"/>; also the database column size.</summary>
    public const int MaxEmailLength = 256;

    /// <summary>Maximum allowed length of <see cref="FirstName"/>; also the database column size.</summary>
    public const int MaxFirstNameLength = 100;

    /// <summary>Maximum allowed length of <see cref="LastName"/>; also the database column size.</summary>
    public const int MaxLastNameLength = 100;

    /// <summary>Maximum allowed length of <see cref="PasswordHash"/>; also the database column size.</summary>
    public const int MaxPasswordHashLength = 512;

    /// <summary>Maximum allowed length of <see cref="PhoneNumber"/>; also the database column size.</summary>
    public const int MaxPhoneNumberLength = 20;

    #endregion

    #region Properties

    /// <summary>The user's first name.</summary>
    public string FirstName { get; private set; } = string.Empty;

    /// <summary>The user's last name.</summary>
    public string LastName { get; private set; } = string.Empty;

    /// <summary>Unique when present.</summary>
    public string? PhoneNumber { get; private set; }

    /// <summary>Unique when present.</summary>
    public string? Email { get; private set; }

    /// <summary>Hash of the local password; null for external-login-only accounts.</summary>
    public string? PasswordHash { get; private set; }

    /// <summary>Inactive users must not authenticate or perform authenticated operations.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>UTC time of the user's most recent successful login; null before the first login.</summary>
    public DateTime? LastLoginAt { get; private set; }

    /// <summary>Consecutive failed password logins, cleared by a successful one.</summary>
    public int FailedLoginAttempts { get; private set; }

    /// <summary>UTC time until which password login is blocked after too many failures; null when not locked. OTP and external login are not affected — they have their own throttling.</summary>
    public DateTime? LockoutUntilUtc { get; private set; }

    /// <summary>The extended, non-authentication profile data. Filled by the persistence layer.</summary>
    public UserProfileEntity? Profile { get; private set; }

    /// <summary>The dedicated instructor information, when the user is an instructor. Filled by the persistence layer.</summary>
    public InstructorProfileEntity? InstructorProfile { get; private set; }

    /// <summary>The roles assigned to this user. Assignments are added and removed by the persistence layer.</summary>
    public ICollection<UserRole> UserRoles { get; } = [];

    #endregion

    #region Construction

    /// <summary>Parameterless constructor required by ORMs (e.g. EF Core). Not intended for direct use — create accounts through <see cref="Create"/>.</summary>
    /// <returns>The resulting value.</returns>
    private User() { }

    /// <summary>Opens an account from already-normalised values: the number is the one the caller verified, the hash the one the caller produced (an external-login account has none), and neither is re-checked here.</summary>
    /// <param name="firstName">The given name; an account always carries one. Will be trimmed.</param>
    /// <param name="lastName">The family name. Will be trimmed; a provider that releases no surname leaves it empty.</param>
    /// <param name="phoneNumber">The sign-in number, already verified by the calling flow.</param>
    /// <param name="email">The e-mail address, when the flow knows one.</param>
    /// <param name="passwordHash">The hashed local password, or null when the account has no password.</param>
    /// <param name="isActive">Whether the account may sign in; an administrator can open a disabled one.</param>
    /// <returns>
    /// A successful <see cref="Result{T}"/> containing the new account,
    /// or a failure describing the first violated invariant.
    /// </returns>
    public static Result<User> Create(
        string firstName,
        string lastName,
        string? phoneNumber = null,
        string? email = null,
        string? passwordHash = null,
        bool isActive = true)
    {
        var user = new User { Id = UserId.From(Guid.NewGuid()) };

        var applied = user.Apply(firstName, lastName, phoneNumber, email, passwordHash, isActive);
        return applied.IsFailure ? applied.Error : user;
    }

    /// <summary>Trims, validates and assigns every editable value.</summary>
    /// <param name="firstName">The given name. Will be trimmed.</param>
    /// <param name="lastName">The family name. Will be trimmed.</param>
    /// <param name="phoneNumber">The sign-in number, or null when the account has none.</param>
    /// <param name="email">The e-mail address, or null when the account has none.</param>
    /// <param name="passwordHash">The stored hash, or null when the account has no local password.</param>
    /// <param name="isActive">Whether the account may sign in.</param>
    /// <returns>A successful <see cref="Result"/> if all rules pass; otherwise a validation failure.</returns>
    private Result Apply(
        string firstName,
        string lastName,
        string? phoneNumber,
        string? email,
        string? passwordHash,
        bool isActive)
    {
        var trimmedFirstName = firstName?.Trim();
        var trimmedLastName = lastName?.Trim();

        // Every flow that reaches this point either asks for the given name or synthesises one from
        // the provider claims, so an account without a name to show is a caller mistake, not user input.
        if (string.IsNullOrWhiteSpace(trimmedFirstName))
            return UserErrors.FieldRequired(nameof(FirstName));

        if (trimmedFirstName.Length > MaxFirstNameLength)
            return UserErrors.FieldTooLong(nameof(FirstName), MaxFirstNameLength);

        if (trimmedLastName?.Length > MaxLastNameLength)
            return UserErrors.FieldTooLong(nameof(LastName), MaxLastNameLength);

        if (phoneNumber?.Length > MaxPhoneNumberLength)
            return UserErrors.FieldTooLong(nameof(PhoneNumber), MaxPhoneNumberLength);

        if (email?.Length > MaxEmailLength)
            return UserErrors.FieldTooLong(nameof(Email), MaxEmailLength);

        if (passwordHash?.Length > MaxPasswordHashLength)
            return UserErrors.FieldTooLong(nameof(PasswordHash), MaxPasswordHashLength);

        FirstName = trimmedFirstName;
        LastName = trimmedLastName ?? string.Empty;
        PhoneNumber = phoneNumber;
        Email = email;
        PasswordHash = passwordHash;
        IsActive = isActive;

        return Result.Success();
    }

    #endregion

    #region Behaviour

    /// <summary>Rewrites the account details from the admin edit form, after the same shape rules the account was opened with.</summary>
    /// <param name="firstName">The given name. Will be trimmed.</param>
    /// <param name="lastName">The family name. Will be trimmed.</param>
    /// <param name="phoneNumber">The sign-in number, or null to clear it.</param>
    /// <param name="email">The e-mail address, or null to clear it.</param>
    /// <param name="isActive">Whether the account may sign in.</param>
    /// <returns>
    /// A successful <see cref="Result"/> when the update succeeds,
    /// or a failure describing the first violated invariant. On failure, the instance is left unchanged.
    /// </returns>
    public Result UpdateProfile(string firstName, string lastName, string? phoneNumber, string? email, bool isActive)
        // The hash is not part of this edit, so the current one is passed only so its column rule still covers it.
        => Apply(firstName, lastName, phoneNumber, email, PasswordHash, isActive);

    /// <summary>Attaches a sign-in number the caller already proved — through an OTP code while the owner sets a password, or through the configured value while the super admin account is seeded.</summary>
    /// <param name="phoneNumber">The number in the form the store keeps it.</param>
    public void BindPhoneNumber(string phoneNumber) => PhoneNumber = phoneNumber;

    /// <summary>Enables or disables the account; a disabled account cannot authenticate.</summary>
    /// <param name="isActive">The state to move to.</param>
    public void SetActive(bool isActive) => IsActive = isActive;

    /// <summary>Stores a new local password and clears the failed-login state, because the credential that produced it has just been replaced.</summary>
    /// <param name="passwordHash">The hash of the new password; never the password itself.</param>
    public void SetPassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        FailedLoginAttempts = 0;
        LockoutUntilUtc = null;
    }

    /// <summary>Counts one failed password attempt, locking the account when the threshold is reached.</summary>
    /// <param name="maxFailedAttempts">How many failures are tolerated before the lockout.</param>
    /// <param name="lockoutMinutes">How long the account stays blocked once it is reached.</param>
    /// <param name="utcNow">The current UTC time the lockout window is measured from.</param>
    public void RecordFailedAttempt(int maxFailedAttempts, int lockoutMinutes, DateTime utcNow)
    {
        FailedLoginAttempts++;

        if (FailedLoginAttempts < maxFailedAttempts)
            return;

        LockoutUntilUtc = utcNow.AddMinutes(lockoutMinutes);
        FailedLoginAttempts = 0;
    }

    /// <summary>Marks a successful sign-in: the timestamp moves and the failure state is cleared.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void RecordSuccessfulLogin(DateTime utcNow)
    {
        LastLoginAt = utcNow;
        FailedLoginAttempts = 0;
        LockoutUntilUtc = null;
    }

    /// <summary>Whether password sign-in is currently blocked by too many failures.</summary>
    /// <param name="utcNow">The current UTC time compared against the lockout window.</param>
    /// <returns>True when the condition holds.</returns>
    public bool IsLockedOut(DateTime utcNow) => LockoutUntilUtc is { } until && until > utcNow;

    #endregion
}

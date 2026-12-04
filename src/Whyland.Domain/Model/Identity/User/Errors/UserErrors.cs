using Whyland.Domain.Common.Errors;

using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Domain.Model.Identity.User.Errors;

/// <summary>Every failure the <see cref="UserEntity"/> aggregate can report, whether it is raised while signing in, while self-serving a password, or while an administrator edits the account.</summary>
public static class UserErrors
{
    #region Sign-in and registration

    /// <summary>The submitted one-time code is unknown, wrong, expired or already exhausted. One code for every case so the response cannot tell an attacker which of the four happened.</summary>
    /// <returns>The error for a wrong verification code.</returns>
    public static DomainError InvalidOtp() =>
        DomainError.For<UserEntity>(nameof(InvalidOtp), ErrorType.Unauthorized);

    /// <summary>A new code was requested before the cooldown of the previous one elapsed.</summary>
    /// <returns>The error for asking for a new code too soon.</returns>
    public static DomainError OtpCooldown() =>
        DomainError.For<UserEntity>(nameof(OtpCooldown), ErrorType.Validation);

    /// <summary>Sign-in could not complete for a reason the user cannot act on.</summary>
    /// <returns>The error for a rejected sign-in.</returns>
    public static DomainError LoginFailed() =>
        DomainError.For<UserEntity>(nameof(LoginFailed), ErrorType.Unexpected);

    /// <summary>The registration ticket is unknown, already used or expired, so the phone must be verified again.</summary>
    /// <returns>The error for a malformed registration ticket.</returns>
    public static DomainError InvalidTicket() =>
        DomainError.For<UserEntity>(nameof(InvalidTicket), ErrorType.Unauthorized);

    /// <summary>The verified phone already belongs to an account, so registration ends and sign-in begins.</summary>
    /// <returns>The error for a registration that clashes with an existing account.</returns>
    public static DomainError RegistrationConflict() =>
        DomainError.For<UserEntity>(nameof(RegistrationConflict), ErrorType.Conflict);

    /// <summary>Unknown account or wrong password. Both cases answer with this single error so the endpoint cannot be used to discover which identifiers have an account.</summary>
    /// <returns>The error for a wrong user name or password.</returns>
    public static DomainError InvalidCredentials() =>
        DomainError.For<UserEntity>(nameof(InvalidCredentials), ErrorType.Unauthorized);

    /// <summary>Too many failed password attempts; the account is locked until the lockout window passes.</summary>
    /// <returns>The error for an account blocked by failed attempts.</returns>
    public static DomainError AccountLockedOut() =>
        DomainError.For<UserEntity>(nameof(AccountLockedOut), ErrorType.Unauthorized);

    #endregion

    #region  Passwords

    /// <summary>The current password did not match. Only ever shown to the signed-in owner of the account.</summary>
    /// <returns>The error for a wrong current password.</returns>
    public static DomainError WrongPassword() =>
        DomainError.For<UserEntity>(nameof(WrongPassword), ErrorType.Unauthorized);

    /// <summary>The account has no password yet, so this belongs to the set-password flow instead.</summary>
    /// <returns>The error for an account that has no password yet.</returns>
    public static DomainError PasswordNotSet() =>
        DomainError.For<UserEntity>(nameof(PasswordNotSet), ErrorType.Validation);

    /// <summary>The account already has a password, so this belongs to the change-password flow instead.</summary>
    /// <returns>The error for an account that already has a password.</returns>
    public static DomainError AlreadyHasPassword() =>
        DomainError.For<UserEntity>(nameof(AlreadyHasPassword), ErrorType.Validation);

    /// <summary>The chosen password is too weak: it needs at least one letter and one digit.</summary>
    /// <returns>The error for a password that misses the rules.</returns>
    public static DomainError PasswordTooWeak() =>
        DomainError.For<UserEntity>(nameof(PasswordTooWeak), ErrorType.Validation);

    #endregion

    #region  Phone binding

    /// <summary>The phone number is already attached to another account, so it cannot be bound twice. Raised both when the owner binds a number while setting a password and when an administrator submits it.</summary>
    /// <param name="phoneNumber">The number that is taken; echoed back so the user sees which input clashed.</param>
    /// <returns>The error for a phone number another account uses.</returns>
    public static DomainError PhoneTaken(string phoneNumber) =>
        DomainError.For<UserEntity>(nameof(PhoneTaken), ErrorType.Conflict, field: nameof(UserEntity.PhoneNumber), ("PhoneNumber", phoneNumber));

    /// <summary>The account already has a verified number, so no binding code is needed.</summary>
    /// <returns>The error for a phone number the account already verified.</returns>
    public static DomainError PhoneAlreadySet() =>
        DomainError.For<UserEntity>(nameof(PhoneAlreadySet), ErrorType.Validation);

    /// <summary>A password is being set on an account with no number, so the number and its code are required.</summary>
    /// <returns>The error for a missing phone number.</returns>
    public static DomainError PhoneRequired() =>
        DomainError.For<UserEntity>(nameof(PhoneRequired), ErrorType.Validation);

    #endregion

    #region  Fields

    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<UserEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<UserEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    #endregion

    #region  Administration 

    /// <summary>No account exists with the given identifier.</summary>
    /// <param name="id">The identifier that was looked up.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(UserId id) =>
        DomainError.For<UserEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The e-mail is already attached to another account.</summary>
    /// <param name="email">The address that is taken.</param>
    /// <returns>The error for an e-mail another account uses.</returns>
    public static DomainError EmailTaken(string email) =>
        DomainError.For<UserEntity>(nameof(EmailTaken), ErrorType.Conflict, field: nameof(UserEntity.Email), ("Email", email));

    /// <summary>None of the submitted role identifiers exists, so the assignment cannot be saved.</summary>
    /// <returns>The error for assigned roles that no longer exist.</returns>
    public static DomainError RolesNotFound() =>
        DomainError.For<UserEntity>(nameof(RolesNotFound), ErrorType.Validation, field: nameof(UserEntity.UserRoles));

    /// <summary>The seeded super admin stays active; deactivating it would lock everyone out of the panel.</summary>
    /// <returns>The error for changing the super-admin account.</returns>
    public static DomainError SuperAdminProtected() =>
        DomainError.For<UserEntity>(nameof(SuperAdminProtected), ErrorType.Business);

    /// <summary>The account could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<UserEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The account could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<UserEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The accounts could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<UserEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The assignable roles could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the roles could not be read.</returns>
    public static DomainError RolesListFailed() =>
        DomainError.For<UserEntity>(nameof(RolesListFailed), ErrorType.Unexpected);

    #endregion
}

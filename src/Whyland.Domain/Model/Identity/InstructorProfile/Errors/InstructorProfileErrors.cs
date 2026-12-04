using Whyland.Domain.Common.Errors;

using InstructorProfileEntity = Whyland.Domain.Model.Identity.InstructorProfile.Entities.InstructorProfile;

namespace Whyland.Domain.Model.Identity.InstructorProfile.Errors;

/// <summary>Every failure the <see cref="InstructorProfileEntity"/> aggregate and its handlers can report. The wording lives in the localization catalog.</summary>
public static class InstructorProfileErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<InstructorProfileEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The field.</param>
    /// <param name="max">The max.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<InstructorProfileEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The sheba number is not exactly twenty-four digits.</summary>
    /// <returns>The error for a malformed IBAN.</returns>
    public static DomainError InvalidShebaNumber() =>
        DomainError.For<InstructorProfileEntity>(nameof(InvalidShebaNumber), ErrorType.Validation, field: "ShebaNumber");

    /// <summary>The bank account number is not the expected 6–20 digits.</summary>
    /// <returns>The error for a malformed account number.</returns>
    public static DomainError InvalidBankAccountNumber() =>
        DomainError.For<InstructorProfileEntity>(nameof(InvalidBankAccountNumber), ErrorType.Validation, field: "BankAccountNumber");

    /// <summary>A social link is not an absolute http(s) address.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The error for a malformed social profile link.</returns>
    public static DomainError InvalidSocialUrl(string field) =>
        DomainError.For<InstructorProfileEntity>(nameof(InvalidSocialUrl), ErrorType.Validation, field: field);

    /// <summary>No instructor profile exists with the given identifier.</summary>
    /// <param name="id">The identifier of the record.</param>
    /// <returns>The not-found error for the entity.</returns>
    public static DomainError NotFound(InstructorProfileId id) =>
        DomainError.For<InstructorProfileEntity>(nameof(NotFound), ErrorType.NotFound, field: null, ("Id", id));

    /// <summary>The account already has an instructor profile.</summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The error for a record that already exists.</returns>
    public static DomainError AlreadyExists(UserId userId) =>
        DomainError.For<InstructorProfileEntity>(nameof(AlreadyExists), ErrorType.Conflict, field: null, ("UserId", userId));

    /// <summary>The account the profile belongs to does not exist.</summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The error for a user that does not exist.</returns>
    public static DomainError UserNotFound(UserId userId) =>
        DomainError.For<InstructorProfileEntity>(nameof(UserNotFound), ErrorType.NotFound, field: "UserId", ("UserId", userId));

    /// <summary>The account exists but is disabled and cannot be made an instructor.</summary>
    /// <param name="userId">The user id.</param>
    /// <returns>The error for a disabled account.</returns>
    public static DomainError UserInactive(UserId userId) =>
        DomainError.For<InstructorProfileEntity>(nameof(UserInactive), ErrorType.Validation, field: "UserId", ("UserId", userId));

    /// <summary>The profile could not be created (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be created.</returns>
    public static DomainError CreateFailed() =>
        DomainError.For<InstructorProfileEntity>(nameof(CreateFailed), ErrorType.Unexpected);

    /// <summary>The profile could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<InstructorProfileEntity>(nameof(UpdateFailed), ErrorType.Unexpected);

    /// <summary>The profiles could not be read (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the list could not be read.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<InstructorProfileEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The requested profile could not be read (persistence failure).</summary>
    /// <returns>The error saying the record could not be read.</returns>
    public static DomainError DetailsFailed() =>
        DomainError.For<InstructorProfileEntity>(nameof(DetailsFailed), ErrorType.Unexpected);

    /// <summary>The account options for the create form could not be read (persistence failure).</summary>
    /// <returns>The error saying the options could not be read.</returns>
    public static DomainError OptionsFailed() =>
        DomainError.For<InstructorProfileEntity>(nameof(OptionsFailed), ErrorType.Unexpected);
}

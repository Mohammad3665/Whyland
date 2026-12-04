using Whyland.Domain.Common.Errors;

using UserProfileEntity = Whyland.Domain.Model.Identity.UserProfile.Entities.UserProfile;

namespace Whyland.Domain.Model.Identity.UserProfile.Errors;

/// <summary>Every failure the <see cref="UserProfileEntity"/> aggregate can report, including the ones raised by the handlers that save or read it.</summary>
public static class UserProfileErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<UserProfileEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<UserProfileEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>The date of birth lies in the future, which no account can have.</summary>
    /// <returns>The error for an implausible birth date.</returns>
    public static DomainError InvalidBirthDate() =>
        DomainError.For<UserProfileEntity>(
            nameof(InvalidBirthDate), ErrorType.Validation, nameof(UserProfileEntity.BirthDate));

    /// <summary>The gender is not one of the values the system knows.</summary>
    /// <returns>The error for an unknown gender value.</returns>
    public static DomainError InvalidGender() =>
        DomainError.For<UserProfileEntity>(
            nameof(InvalidGender), ErrorType.Validation, nameof(UserProfileEntity.Gender));

    /// <summary>The profile could not be saved (persistence failure); masked behind a generic message.</summary>
    /// <returns>The error saying the record could not be updated.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<UserProfileEntity>(nameof(UpdateFailed), ErrorType.Unexpected);
}

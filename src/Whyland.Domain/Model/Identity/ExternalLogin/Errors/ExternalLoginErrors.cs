using Whyland.Domain.Common.Errors;

using ExternalLoginEntity = Whyland.Domain.Model.Identity.ExternalLogin.Entities.ExternalLogin;

namespace Whyland.Domain.Model.Identity.ExternalLogin.Errors;

/// <summary>Every failure the <see cref="ExternalLoginEntity"/> entity can report.</summary>
public static class ExternalLoginErrors
{
    /// <summary>The specified field is required but was empty or whitespace.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <returns>The error for a required field that was left empty.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For(nameof(ExternalLogin), nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified field exceeds its maximum allowed length.</summary>
    /// <param name="field">The name of the offending field.</param>
    /// <param name="max">The maximum allowed length.</param>
    /// <returns>The error for a field that exceeds its length limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For(
            nameof(ExternalLogin), nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));
}

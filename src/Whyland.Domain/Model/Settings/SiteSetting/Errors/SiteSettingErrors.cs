using Whyland.Domain.Common.Errors;
using SiteSettingEntity = Whyland.Domain.Model.Settings.SiteSetting.Entities.SiteSetting;

namespace Whyland.Domain.Model.Settings.SiteSetting.Errors;

/// <summary>
/// Domain and handler errors for <see cref="SiteSettingEntity"/> configuration management (s4.11).
/// </summary>
/// <remarks>
/// Each factory returns a parameterized <see cref="DomainError"/> whose Persian wording is resolved
/// from <c>settings.fa-IR.localization.json</c> without hardcoding user-facing strings in C#.
/// </remarks>
public static class SiteSettingErrors
{
    /// <summary>The specified setting field is required but was submitted blank.</summary>
    /// <param name="field">Canonical key or property name of the missing setting field.</param>
    /// <returns>A validation <see cref="DomainError"/> describing the missing field.</returns>
    public static DomainError FieldRequired(string field) =>
        DomainError.For<SiteSettingEntity>(nameof(FieldRequired), ErrorType.Validation, field: field);

    /// <summary>The specified setting value or metadata exceeds its database column limit.</summary>
    /// <param name="field">Canonical key or property name of the oversized field.</param>
    /// <param name="max">Maximum permitted character count for the column.</param>
    /// <returns>A validation <see cref="DomainError"/> carrying the column limit.</returns>
    public static DomainError FieldTooLong(string field, int max) =>
        DomainError.For<SiteSettingEntity>(nameof(FieldTooLong), ErrorType.Validation, field: field, ("Max", max));

    /// <summary>No active setting exists with the requested lookup key.</summary>
    /// <param name="key">The setting lookup key that failed to match any live record.</param>
    /// <returns>A not-found <see cref="DomainError"/> naming the requested key.</returns>
    public static DomainError NotFoundByKey(string key) =>
        DomainError.For<SiteSettingEntity>(nameof(NotFoundByKey), ErrorType.NotFound, field: null, ("Key", key));

    /// <summary>The requested <see cref="Enums.SettingGroup"/> enum value is undefined.</summary>
    /// <returns>A validation <see cref="DomainError"/> indicating an unrecognized group.</returns>
    public static DomainError InvalidGroup() =>
        DomainError.For<SiteSettingEntity>(nameof(InvalidGroup), ErrorType.Validation);

    /// <summary>The settings list could not be read due to an unexpected persistence error.</summary>
    /// <returns>An unexpected <see cref="DomainError"/> masking low-level storage details.</returns>
    public static DomainError ListFailed() =>
        DomainError.For<SiteSettingEntity>(nameof(ListFailed), ErrorType.Unexpected);

    /// <summary>The updated setting values could not be persisted to PostgreSQL.</summary>
    /// <returns>An unexpected <see cref="DomainError"/> masking low-level persistence failures.</returns>
    public static DomainError UpdateFailed() =>
        DomainError.For<SiteSettingEntity>(nameof(UpdateFailed), ErrorType.Unexpected);
}

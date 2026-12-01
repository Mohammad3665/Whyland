using Whyland.Domain.Model.Settings.SiteSetting.Enums;
using Whyland.Domain.Model.Settings.SiteSetting.Errors;
using Whyland.Shared.Results;

namespace Whyland.Domain.Model.Settings.SiteSetting.Entities;

/// <summary>
/// An editable site configuration entry stored as a key/value pair with metadata (s4.11).
/// </summary>
public class SiteSetting : BaseEntity<SiteSettingId>, ISoftDeletable
{
    #region Limits

    // Every column length is declared once on the entity that owns the column, so the
    // EF mapping, the request validators and the domain rules all read the same number.
    // Changing a size means editing one line here.

    /// <summary>Maximum allowed length of <see cref="Description"/>; also the database column size.</summary>
    public const int MaxDescriptionLength = 500;

    /// <summary>Maximum allowed length of <see cref="Key"/>; also the database column size.</summary>
    public const int MaxKeyLength = 200;

    /// <summary>Maximum allowed length of <see cref="Value"/>; also the database column size.</summary>
    public const int MaxValueLength = 2000;

    #endregion

    #region Properties

    /// <summary>
    /// Unique lookup key of the setting (e.g. "site.title").
    /// </summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>
    /// The stored value, to be interpreted according to <see cref="DataType"/>.
    /// </summary>
    public string? Value { get; private set; }

    /// <summary>
    /// The section of the admin panel the setting is managed from.
    /// </summary>
    public SettingGroup Group { get; private set; }

    /// <summary>
    /// The logical type of <see cref="Value"/> (string, boolean, number, ...).
    /// </summary>
    public SettingDataType DataType { get; private set; }

    /// <summary>
    /// Public settings are readable by the anonymous site, others only by managers.
    /// </summary>
    public bool IsPublic { get; private set; }

    /// <summary>
    /// Human-readable explanation shown next to the setting in the admin panel.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// The identifier of the user who performed the soft-delete operation.
    /// </summary>
    public UserId? DeletedBy { get; private set; }

    /// <summary>
    /// Indicates whether the entity has been soft-deleted and must be excluded from ordinary queries.
    /// </summary>
    public bool IsDeleted { get; private set; }

    /// <summary>
    /// The UTC time at which the entity was soft-deleted.
    /// </summary>
    public DateTime? DeletedAt { get; private set; }

    #endregion

    #region Construction & Mutations

    /// <summary>
    /// Parameterless constructor required by ORMs (e.g. EF Core).
    /// </summary>
    private SiteSetting() { }

    /// <summary>
    /// Creates a new <see cref="SiteSetting"/> entry after normalizing, validating and assigning all inputs.
    /// </summary>
    /// <remarks>
    /// Key and description lengths are bounded by <see cref="MaxKeyLength"/> and
    /// <see cref="MaxDescriptionLength"/>, and <paramref name="value"/> passes through the same
    /// validation path used by <see cref="UpdateValue"/>.
    /// </remarks>
    /// <param name="key">Unique dot-delimited lookup key of the setting. Will be trimmed.</param>
    /// <param name="value">Optional initial value stored for the setting.</param>
    /// <param name="group">The admin-panel section that manages this setting.</param>
    /// <param name="dataType">The logical type describing how <paramref name="value"/> is parsed.</param>
    /// <param name="isPublic">Whether the setting can be read anonymously on public pages.</param>
    /// <param name="description">Optional human-readable description shown to administrators.</param>
    /// <returns>
    /// A successful <see cref="Result{T}"/> carrying the new entity, or a validation failure
    /// describing the first violated domain invariant.
    /// </returns>
    public static Result<SiteSetting> Create(
        string key,
        string? value,
        SettingGroup group,
        SettingDataType dataType,
        bool isPublic = true,
        string? description = null)
    {
        var trimmedKey = key?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedKey))
            return SiteSettingErrors.FieldRequired(nameof(Key));

        if (trimmedKey.Length > MaxKeyLength)
            return SiteSettingErrors.FieldTooLong(nameof(Key), MaxKeyLength);

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is { Length: > MaxDescriptionLength })
            return SiteSettingErrors.FieldTooLong(nameof(Description), MaxDescriptionLength);

        var setting = new SiteSetting
        {
            Key = trimmedKey,
            Group = group,
            DataType = dataType,
            IsPublic = isPublic,
            Description = trimmedDescription,
        };

        var valueApplied = setting.UpdateValue(value);
        return valueApplied.IsFailure ? valueApplied.Error : setting;
    }

    /// <summary>
    /// Normalizes, validates maximum length and updates the stored value of this setting.
    /// </summary>
    /// <remarks>
    /// Empty or whitespace-only inputs normalize to <c>null</c> so callers can safely clear
    /// optional settings and fall back to shipped defaults. On failure, <see cref="Value"/> is
    /// left untouched.
    /// </remarks>
    /// <param name="value">The new setting value to validate and persist.</param>
    /// <returns>
    /// <see cref="Result.Success"/> when the value fits within <see cref="MaxValueLength"/>;
    /// otherwise a <see cref="SiteSettingErrors.FieldTooLong"/> validation error.
    /// </returns>
    public Result UpdateValue(string? value)
    {
        var normalized = value?.Trim();
        if (normalized is { Length: > MaxValueLength })
            return SiteSettingErrors.FieldTooLong(nameof(Value), MaxValueLength);

        Value = string.IsNullOrEmpty(normalized) ? null : normalized;
        return Result.Success();
    }

    #endregion
}

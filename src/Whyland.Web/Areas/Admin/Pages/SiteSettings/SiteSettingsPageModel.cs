using System.Globalization;
using Whyland.Application.Features.Admin.SiteSettings;
using Whyland.Application.Features.Admin.SiteSettings.Commands.UpdateGroup;
using Whyland.Application.Features.Admin.SiteSettings.Queries.GetByGroup;
using Whyland.Domain.Model.Settings.SiteSetting.Enums;
using Whyland.Shared.Text;

namespace Whyland.Web.Areas.Admin.Pages.SiteSettings;

/// <summary>
/// Shared Razor Page base for the Admin «تنظیمات سایت» pages (<see cref="SettingGroup"/>).
/// </summary>
/// <remarks>
/// Every settings page renders its current persisted values read-only first, opens a single edit
/// modal, and submits multipart changes to <see cref="OnPostSaveGroupAsync"/> gated by
/// <see cref="Permissions.Settings.Edit"/>. Centralizing load and save here keeps all four
/// sections consistent in permission checks, audit stamps and JSON response envelopes.
/// </remarks>
/// <param name="dispatcher">CQRS dispatcher used to query and save settings groups.</param>
/// <param name="authorizationService">Checks the write permission key on <c>OnPostSaveGroupAsync</c>.</param>
public abstract class SiteSettingsPageModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : AdminPageModel(authorizationService)
{
    #region Fields & Properties

    /// <summary>Jalali calendar instance used to render group audit timestamps in Persian.</summary>
    private static readonly PersianCalendar Persian = new();

    /// <summary>The <see cref="SettingGroup"/> section owned by the derived Razor Page.</summary>
    protected abstract SettingGroup Group { get; }

    /// <summary>Loaded settings for <see cref="Group"/> keyed by canonical <c>SiteSetting.Key</c>.</summary>
    public IReadOnlyDictionary<string, string?> Values { get; private set; } =
        new Dictionary<string, string?>(StringComparer.Ordinal);

    /// <summary>Formatted Jalali timestamp of the latest modification in the group, or <c>—</c>.</summary>
    public string LastUpdatedText { get; private set; } = "—";

    /// <summary>Display name of the administrator who last updated the group, or the initial seed label.</summary>
    public string LastUpdatedBy { get; private set; } = "سیستم (مقدار اولیه)";

    #endregion

    #region View Helpers

    /// <summary>
    /// Returns the persisted non-empty setting value for <paramref name="key"/>, or <paramref name="fallback"/>.
    /// </summary>
    /// <param name="key">Canonical dot-delimited setting key.</param>
    /// <param name="fallback">Default value used when the key is missing or whitespace.</param>
    /// <returns>Trimmed setting value or <paramref name="fallback"/>.</returns>
    public string ValueOr(string key, string fallback = "")
        => Values.TryGetValue(key, out var raw) && !string.IsNullOrWhiteSpace(raw)
            ? raw.Trim()
            : fallback;

    /// <summary>
    /// Returns the raw stored string for <paramref name="key"/> without fallback substitution.
    /// </summary>
    /// <param name="key">Canonical dot-delimited setting key.</param>
    /// <returns>Stored value when present, or <see cref="string.Empty"/>.</returns>
    public string RawValue(string key)
        => Values.TryGetValue(key, out var raw) && raw is not null
            ? raw
            : string.Empty;

    #endregion

    #region Handlers

    /// <summary>
    /// Loads the current values and formatted audit footer fields for <see cref="Group"/>.
    /// </summary>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>A task representing completion of the page data load.</returns>
    protected async Task LoadGroupAsync(CancellationToken ct = default)
    {
        var result = await dispatcher.Send(new GetSiteSettingsByGroupQuery(Group), ct);
        if (result.IsFailure || result.Data is null)
            return;

        Values = result.Data.Values;
        LastUpdatedText = FormatPersianTimestamp(result.Data.LastUpdatedAt);
        LastUpdatedBy = ResolveAuthor(result.Data.LastUpdatedByName);
    }

    /// <summary>
    /// Persists multipart text entries, uploaded image files, and cleared image markers submitted
    /// by the admin modal (<c>?handler=SaveGroup</c>).
    /// </summary>
    /// <remarks>
    /// Requires <see cref="Permissions.Settings.Edit"/>; reading the group via page load alone never
    /// permits mutation.
    /// </remarks>
    /// <param name="ct">A token to cancel the asynchronous form processing and save command.</param>
    /// <returns>
    /// JSON <c>{isSuccess, message, data}</c> envelope carrying the saved values and updated audit stamp,
    /// or 400/403 with a localized error message.
    /// </returns>
    public async Task<IActionResult> OnPostSaveGroupAsync(CancellationToken ct)
    {
        var denied = await DenyUnlessAsync(Permissions.Settings.Edit);
        if (denied is not null)
            return denied;

        var form = await Request.ReadFormAsync(ct);

        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var entry in form)
        {
            if (entry.Key.StartsWith("values[", StringComparison.Ordinal) && entry.Key.EndsWith(']'))
            {
                var settingKey = entry.Key["values[".Length..^1];
                if (!string.IsNullOrWhiteSpace(settingKey))
                    values[settingKey] = entry.Value.FirstOrDefault();
            }
        }

        var clearedKeys = form["clearedKeys"]
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.Trim())
            .ToHashSet(StringComparer.Ordinal);

        var openedStreams = new List<Stream>();
        try
        {
            var uploads = new Dictionary<string, SiteSettingImageUpload>(StringComparer.Ordinal);
            foreach (var file in form.Files)
            {
                if (file.Length <= 0 || !file.Name.StartsWith("files[", StringComparison.Ordinal) || !file.Name.EndsWith(']'))
                    continue;

                var settingKey = file.Name["files[".Length..^1];
                if (string.IsNullOrWhiteSpace(settingKey))
                    continue;

                var stream = file.OpenReadStream();
                openedStreams.Add(stream);
                uploads[settingKey] = new SiteSettingImageUpload(stream, file.FileName, file.ContentType, file.Length);
            }

            var result = await dispatcher.Send(
                new UpdateSiteSettingGroupCommand(Group, values, uploads, clearedKeys),
                ct);

            if (result.IsFailure || result.Data is null)
            {
                return new JsonResult(new
                {
                    isSuccess = false,
                    message = MainMessage(result.Error),
                })
                {
                    StatusCode = StatusCodes.Status400BadRequest,
                };
            }

            return new JsonResult(new
            {
                isSuccess = true,
                message = (string?)null,
                data = new
                {
                    values = result.Data.Values,
                    lastUpdatedText = FormatPersianTimestamp(result.Data.LastUpdatedAt),
                    lastUpdatedBy = ResolveAuthor(result.Data.LastUpdatedByName),
                },
            });
        }
        finally
        {
            foreach (var stream in openedStreams)
                await stream.DisposeAsync();
        }
    }

    #endregion

    #region Audit Formatting Helpers

    /// <summary>Resolves a fallback author label when a group has only seeded system rows.</summary>
    /// <param name="authorName">Actor name resolved from the database, if available.</param>
    /// <returns>Trimmed display name or default initial-seed actor caption.</returns>
    private static string ResolveAuthor(string? authorName)
        => string.IsNullOrWhiteSpace(authorName) ? "سیستم (مقدار اولیه)" : authorName.Trim();

    /// <summary>
    /// Formats a UTC audit timestamp as a Persian-digit Tehran (<c>UTC+03:30</c>) Jalali stamp.
    /// </summary>
    /// <param name="utc">UTC timestamp stored in <c>CreatedAt</c> / <c>UpdatedAt</c>, or null.</param>
    /// <returns>Formatted timestamp like <c>۱۴۰۵/۰۹/۱۰ - ۱۹:۳۰</c>, or <c>—</c> when <paramref name="utc"/> is null.</returns>
    private static string FormatPersianTimestamp(DateTime? utc)
    {
        if (utc is null)
            return "—";

        var iranTime = DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).AddHours(3.5);
        var formatted = string.Create(
            CultureInfo.InvariantCulture,
            $"{Persian.GetYear(iranTime):0000}/{Persian.GetMonth(iranTime):00}/{Persian.GetDayOfMonth(iranTime):00} - {iranTime:HH:mm}");
        return Digits.ToPersian(formatted);
    }

    #endregion
}

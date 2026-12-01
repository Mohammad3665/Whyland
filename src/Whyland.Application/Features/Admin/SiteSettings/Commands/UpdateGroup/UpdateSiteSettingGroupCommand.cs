using Whyland.Shared.Dtos.Settings;

namespace Whyland.Application.Features.Admin.SiteSettings.Commands.UpdateGroup;

/// <summary>
/// Command that saves all edited text settings, uploaded branding/SEO image files, and cleared image
/// markers submitted for one <see cref="SettingGroup"/>.
/// </summary>
/// <remarks>
/// Returns the refreshed <see cref="SiteSettingGroupViewDto"/> so the admin UI can immediately sync
/// its read-only cards and last-updated audit footer without issuing a second request.
/// </remarks>
/// <param name="Group">Target setting section being updated.</param>
/// <param name="Values">Map of canonical setting keys to their submitted string values.</param>
/// <param name="ImageUploads">Map of image setting keys to newly uploaded binary streams.</param>
/// <param name="ClearedImageKeys">Collection of image setting keys explicitly cleared by the administrator.</param>
public sealed record UpdateSiteSettingGroupCommand(
    SettingGroup Group,
    IReadOnlyDictionary<string, string?> Values,
    IReadOnlyDictionary<string, SiteSettingImageUpload> ImageUploads,
    IReadOnlyCollection<string> ClearedImageKeys) : ICommand<SiteSettingGroupViewDto>;

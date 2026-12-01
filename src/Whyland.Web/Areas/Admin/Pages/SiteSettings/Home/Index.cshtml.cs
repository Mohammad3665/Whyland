using Whyland.Domain.Model.Settings.SiteSetting.Enums;

namespace Whyland.Web.Areas.Admin.Pages.SiteSettings.Home;

/// <summary>
/// «تنظیمات صفحه اصلی» page:
/// manages landing-page copy across the Hero banner, Featured Courses header, LMS features, Academy CTA banner and Blog header.
/// </summary>
/// <remarks>
/// Protected by <see cref="Permissions.Settings.View"/> on GET and delegates reads and modal
/// mutations to <see cref="SiteSettingsPageModel"/>.
/// </remarks>
/// <param name="dispatcher">CQRS dispatcher forwarded to <see cref="SiteSettingsPageModel"/>.</param>
/// <param name="authorizationService">Authorization service verifying write permissions on save.</param>
[HasPermission(Permissions.Settings.View)]
public class IndexModel(
    IDispatcher dispatcher,
    IAuthorizationService authorizationService) : SiteSettingsPageModel(dispatcher, authorizationService)
{
    /// <summary>Identifies the Home landing-page settings group owned by this page.</summary>
    protected override SettingGroup Group => SettingGroup.Home;

    /// <summary>Loads persisted home-page settings and audit metadata for initial render.</summary>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>A task representing completion of page initialization.</returns>
    public async Task OnGetAsync(CancellationToken ct) => await LoadGroupAsync(ct);
}

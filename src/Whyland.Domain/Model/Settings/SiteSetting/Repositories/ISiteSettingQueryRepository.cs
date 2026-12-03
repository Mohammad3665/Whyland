using Whyland.Domain.Model.Settings.SiteSetting.Enums;
using Whyland.Shared.Dtos.Settings;

namespace Whyland.Domain.Model.Settings.SiteSetting.Repositories;

/// <summary>
/// Dapper read repository for <c>SiteSetting</c> entries and public footer category navigation.
/// </summary>
/// <remarks>
/// Serves non-tracked projections backed by <c>DapperFluentQueryBuilder</c> for both admin
/// management screens and cached public snapshots.
/// </remarks>
public interface ISiteSettingQueryRepository
{
    /// <summary>Maximum number of active root categories displayed in the public site footer.</summary>
    public const int MaxFooterCategories = 5;

    /// <summary>
    /// Returns all active settings in <paramref name="group"/> together with resolved actor display names.
    /// </summary>
    /// <param name="group">The admin configuration section to read.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Ordered list of setting items belonging to <paramref name="group"/>.</returns>
    Task<IReadOnlyList<SiteSettingItemDto>> GetByGroupAsync(SettingGroup group, CancellationToken ct = default);

    /// <summary>
    /// Returns every active setting marked as publicly visible (<c>IsPublic = true</c>).
    /// </summary>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Public key/value entries used to build the cached public site snapshot.</returns>
    Task<IReadOnlyList<SiteSettingPublicItemDto>> GetAllPublicAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns up to <see cref="MaxFooterCategories"/> active top-level course categories
    /// (<c>ParentId IS NULL</c>) ordered for the public footer.
    /// </summary>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>At most five root categories rendered in the footer's educational programs column.</returns>
    Task<IReadOnlyList<FooterCategoryLinkDto>> GetFooterCategoriesAsync(CancellationToken ct = default);
}

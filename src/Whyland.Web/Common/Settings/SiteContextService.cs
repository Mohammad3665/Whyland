using Whyland.Application.Common.Abstractions.CQRS;
using Whyland.Application.Features.Settings.Queries.GetFooterCategories;
using Whyland.Application.Features.Settings.Queries.GetPublicSnapshot;
using Whyland.Shared.Dtos.Settings;

namespace Whyland.Web.Common.Settings;

/// <summary>
/// Per-request cached reader for public site configuration (branding, SEO, contact info, landing text)
/// and active root categories used by shared layouts and Razor views.
/// </summary>
/// <remarks>
/// Registered as scoped so the layout, sidebar, partials and view of a single HTTP request dispatch
/// each underlying cached query at most once and always render a mutually consistent snapshot.
/// </remarks>
/// <param name="dispatcher">CQRS dispatcher used to fetch cached settings and footer categories.</param>
public sealed class SiteContextService(IDispatcher dispatcher)
{
    #region Request-Scoped Memoization

    /// <summary>Request-scoped memoized copy of the public site settings snapshot.</summary>
    private SiteSettingsSnapshotDto? _settings;

    /// <summary>Request-scoped memoized copy of active root categories shown in the footer.</summary>
    private IReadOnlyList<FooterCategoryLinkDto>? _footerCategories;

    #endregion

    #region Public Reads

    /// <summary>
    /// Returns the public site settings snapshot for the current request, falling back to
    /// <see cref="SiteSettingsSnapshotDto.Default"/> if the query fails.
    /// </summary>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Populated <see cref="SiteSettingsSnapshotDto"/> for views, layouts and meta tags.</returns>
    public async Task<SiteSettingsSnapshotDto> GetSettingsAsync(CancellationToken ct = default)
    {
        if (_settings is not null)
            return _settings;

        var result = await dispatcher.Send(new GetPublicSiteSettingsQuery(), ct);
        _settings = result.IsSuccess && result.Data is not null
            ? result.Data
            : SiteSettingsSnapshotDto.Default;

        return _settings;
    }

    /// <summary>
    /// Returns active top-level course categories displayed under «برنامه‌های آموزشی» in the footer.
    /// </summary>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Read-only list of root categories, or an empty list if none exist or the query fails.</returns>
    public async Task<IReadOnlyList<FooterCategoryLinkDto>> GetFooterCategoriesAsync(CancellationToken ct = default)
    {
        if (_footerCategories is not null)
            return _footerCategories;

        var result = await dispatcher.Send(new GetFooterCategoriesQuery(), ct);
        _footerCategories = result.IsSuccess && result.Data is not null
            ? result.Data
            : [];

        return _footerCategories;
    }

    #endregion
}

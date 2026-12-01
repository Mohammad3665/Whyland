using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Shared.Dtos.Settings;

namespace Whyland.Application.Features.Settings.Queries.GetPublicSnapshot;

/// <summary>
/// Query returning the cached public site settings snapshot across all configuration groups
/// (<c>General</c>, <c>SEO</c>, <c>Contact</c>, <c>Home</c>).
/// </summary>
/// <remarks>
/// Served transparently from distributed/in-memory cache and repopulated from PostgreSQL on a miss;
/// invalidated immediately whenever an administrator saves any settings group.
/// </remarks>
public sealed record GetPublicSiteSettingsQuery : IQuery<SiteSettingsSnapshotDto>;

/// <summary>
/// Handles <see cref="GetPublicSiteSettingsQuery"/> by delegating to <see cref="SiteSettingsSnapshotReader"/>.
/// </summary>
/// <param name="unitOfWork">Unit of work providing access to <c>SiteSettingQueryRepository</c>.</param>
/// <param name="cache">Application cache storing the materialized public settings snapshot.</param>
public sealed class GetPublicSiteSettingsQueryHandler(
    IUnitOfWork unitOfWork,
    ICacheService cache) : IQueryHandler<GetPublicSiteSettingsQuery, SiteSettingsSnapshotDto>
{
    /// <summary>
    /// Resolves the active public site settings snapshot from cache or PostgreSQL.
    /// </summary>
    /// <param name="query">The snapshot query instance.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>Successful result holding the materialized <see cref="SiteSettingsSnapshotDto"/>.</returns>
    public async Task<Result<SiteSettingsSnapshotDto>> Handle(
        GetPublicSiteSettingsQuery query,
        CancellationToken ct)
        => await SiteSettingsSnapshotReader.GetAsync(unitOfWork, cache, ct);
}

/// <summary>
/// Shared cached reader used by both <see cref="GetPublicSiteSettingsQueryHandler"/> and Application
/// services such as PDF invoice generators without introducing handler-to-dispatcher coupling.
/// </summary>
/// <remarks>
/// Reads through <c>CacheKeys.List&lt;SiteSetting&gt;("public")</c> so both callers benefit from a single
/// cache entry and a single <c>cache.InvalidateAsync&lt;SiteSetting&gt;()</c> invalidation call.
/// </remarks>
internal static class SiteSettingsSnapshotReader
{
    /// <summary>Cache list scope name for anonymous-readable public settings.</summary>
    private const string CacheScope = "public";

    /// <summary>
    /// Returns the cached public settings snapshot, querying PostgreSQL and populating cache if absent.
    /// </summary>
    /// <param name="unitOfWork">Unit of work backing the Dapper fallback query on cache miss.</param>
    /// <param name="cache">Application cache adapter.</param>
    /// <param name="ct">A token to cancel the cache or database round-trip.</param>
    /// <returns>The current <see cref="SiteSettingsSnapshotDto"/>.</returns>
    public static Task<SiteSettingsSnapshotDto> GetAsync(
        IUnitOfWork unitOfWork,
        ICacheService cache,
        CancellationToken ct = default)
        => cache.GetOrSetAsync(
            CacheKeys.List<SiteSetting>(CacheScope),
            async token =>
            {
                var items = await unitOfWork.SiteSettingQueryRepository.GetAllPublicAsync(token);
                var map = items.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
                return SiteSettingsSnapshotDto.FromValues(map);
            },
            cancellationToken: ct);
}

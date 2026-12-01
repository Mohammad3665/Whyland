using Whyland.Shared.Dtos.Settings;

namespace Whyland.Application.Features.Admin.SiteSettings.Queries.GetByGroup;

/// <summary>
/// Admin query loading all settings belonging to <paramref name="Group"/> together with the group's
/// latest audit timestamp and actor name.
/// </summary>
/// <remarks>
/// Bypasses public caching so administrators always inspect live database rows and audit metadata.
/// </remarks>
/// <param name="Group">The configuration section to load for display and editing.</param>
public sealed record GetSiteSettingsByGroupQuery(SettingGroup Group) : IQuery<SiteSettingGroupViewDto>;

/// <summary>
/// Handles <see cref="GetSiteSettingsByGroupQuery"/> by validating the group and shaping the read rows
/// into a single <see cref="SiteSettingGroupViewDto"/>.
/// </summary>
/// <param name="unitOfWork">Unit of work providing access to <c>SiteSettingQueryRepository</c>.</param>
public sealed class GetSiteSettingsByGroupQueryHandler(
    IUnitOfWork unitOfWork) : IQueryHandler<GetSiteSettingsByGroupQuery, SiteSettingGroupViewDto>
{
    /// <summary>
    /// Loads every persisted setting in the requested group along with its newest audit stamp.
    /// </summary>
    /// <param name="query">The query specifying which <see cref="SettingGroup"/> to retrieve.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>
    /// A successful <see cref="Result{T}"/> with the populated view DTO, or
    /// <see cref="SiteSettingErrors.InvalidGroup"/> when <see cref="GetSiteSettingsByGroupQuery.Group"/> is undefined.
    /// </returns>
    public async Task<Result<SiteSettingGroupViewDto>> Handle(
        GetSiteSettingsByGroupQuery query,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(query.Group))
            return SiteSettingErrors.InvalidGroup();

        var items = await unitOfWork.SiteSettingQueryRepository.GetByGroupAsync(query.Group, ct);
        return ToGroupView(query.Group, items);
    }

    /// <summary>
    /// Projects raw <see cref="SiteSettingItemDto"/> rows into a group dictionary and resolves the
    /// most recent update timestamp and editor display name across the group.
    /// </summary>
    /// <remarks>
    /// Shared with the group update handler so initial page loads and post-save JSON payloads always
    /// compute <c>LastUpdatedAt</c> and <c>LastUpdatedByName</c> identically.
    /// </remarks>
    /// <param name="group">The setting group being summarized.</param>
    /// <param name="items">Non-deleted setting rows returned from the query repository.</param>
    /// <returns>Aggregated <see cref="SiteSettingGroupViewDto"/> ready for admin rendering.</returns>
    internal static SiteSettingGroupViewDto ToGroupView(
        SettingGroup group,
        IReadOnlyList<SiteSettingItemDto> items)
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        DateTime? latestAt = null;
        string? latestBy = null;

        foreach (var item in items)
        {
            values[item.Key] = item.Value;

            var effectiveAt = item.UpdatedAt ?? item.CreatedAt;
            if (latestAt is null || effectiveAt > latestAt.Value)
            {
                latestAt = effectiveAt;
                latestBy = item.LastModifiedByName;
            }
        }

        return new SiteSettingGroupViewDto(
            (int)group,
            values,
            latestAt,
            latestBy);
    }
}

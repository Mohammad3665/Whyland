using Whyland.Domain.Model.Settings.SiteSetting.Enums;
using SiteSettingEntity = Whyland.Domain.Model.Settings.SiteSetting.Entities.SiteSetting;

namespace Whyland.Domain.Model.Settings.SiteSetting.Repositories;

/// <summary>
/// EF Core command repository for the <see cref="SiteSettingEntity"/> aggregate.
/// </summary>
/// <remarks>
/// Exposes tracked writes coordinated through the Unit of Work; read-only views and cached public
/// snapshots must instead go through <see cref="ISiteSettingQueryRepository"/>.
/// </remarks>
public interface ISiteSettingCommandRepository
{
    /// <summary>
    /// Returns all tracked, non-deleted settings belonging to <paramref name="group"/>.
    /// </summary>
    /// <param name="group">The admin configuration section to load for editing.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>A list of tracked <see cref="SiteSettingEntity"/> rows in the specified group.</returns>
    Task<List<SiteSettingEntity>> GetByGroupAsync(SettingGroup group, CancellationToken ct = default);

    /// <summary>
    /// Returns a single tracked setting matching <paramref name="key"/>, or null when missing.
    /// </summary>
    /// <param name="key">The unique dot-delimited setting key.</param>
    /// <param name="ct">A token to cancel the asynchronous query.</param>
    /// <returns>The matching tracked <see cref="SiteSettingEntity"/>, or <c>null</c> when absent.</returns>
    Task<SiteSettingEntity?> GetByKeyAsync(string key, CancellationToken ct = default);

    /// <summary>
    /// Stages a newly constructed <see cref="SiteSettingEntity"/> for insertion on commit.
    /// </summary>
    /// <param name="setting">The setting entity to insert.</param>
    /// <param name="ct">A token to cancel the asynchronous add operation.</param>
    /// <returns>A task representing the staged insertion.</returns>
    Task AddAsync(SiteSettingEntity setting, CancellationToken ct = default);

    /// <summary>
    /// Explicitly marks an existing <see cref="SiteSettingEntity"/> instance as modified in EF Core.
    /// </summary>
    /// <param name="setting">The tracked setting whose changes will be persisted on save.</param>
    void Update(SiteSettingEntity setting);
}

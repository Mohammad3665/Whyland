using SiteSettingEntity = Whyland.Domain.Model.Settings.SiteSetting.Entities.SiteSetting;

namespace Whyland.Infrastructure.Persistence.Repositories.Settings.SiteSetting;

/// <summary>
/// The EF Core command repository for the <see cref="SiteSettingEntity"/> aggregate, backed by
/// the shared scoped <see cref="WhylandDbContext"/>; persistence happens through the Unit of Work.
/// </summary>
/// <remarks>
/// Used exclusively for write mutations (<see cref="Update"/>, <see cref="AddAsync"/>); read
/// projections and cached public reads belong in <see cref="SiteSettingQueryRepository"/>.
/// </remarks>
/// <param name="context">The scoped EF Core database context shared by the Unit of Work.</param>
public sealed class SiteSettingCommandRepository(WhylandDbContext context) : ISiteSettingCommandRepository
{
    /// <summary>
    /// Returns all tracked, non-deleted setting entities belonging to <paramref name="group"/>.
    /// </summary>
    /// <param name="group">The admin settings section whose tracked rows should be loaded.</param>
    /// <param name="ct">A token to cancel the database query.</param>
    /// <returns>A list of tracked <see cref="SiteSettingEntity"/> records ordered by identifier.</returns>
    public Task<List<SiteSettingEntity>> GetByGroupAsync(SettingGroup group, CancellationToken ct = default)
        => context.SiteSettings
            .Where(x => x.Group == group)
            .OrderBy(x => x.Id)
            .ToListAsync(ct);

    /// <summary>
    /// Returns a single tracked setting entity matching <paramref name="key"/>, or null when missing.
    /// </summary>
    /// <param name="key">The unique dot-delimited setting key.</param>
    /// <param name="ct">A token to cancel the database query.</param>
    /// <returns>The matching tracked <see cref="SiteSettingEntity"/>, or <c>null</c> when absent.</returns>
    public Task<SiteSettingEntity?> GetByKeyAsync(string key, CancellationToken ct = default)
        => context.SiteSettings
            .FirstOrDefaultAsync(x => x.Key == key, ct);

    /// <summary>
    /// Stages a new <see cref="SiteSettingEntity"/> for insertion on commit.
    /// </summary>
    /// <param name="setting">The entity created via <see cref="SiteSettingEntity.Create"/>.</param>
    /// <param name="ct">A token to cancel the asynchronous add operation.</param>
    /// <returns>A task representing the staged insertion.</returns>
    public async Task AddAsync(SiteSettingEntity setting, CancellationToken ct = default)
        => await context.SiteSettings.AddAsync(setting, ct);

    /// <summary>
    /// Marks a tracked <see cref="SiteSettingEntity"/> row as modified so audit timestamps and updated values persist.
    /// </summary>
    /// <param name="setting">The tracked setting entity to mark as modified.</param>
    public void Update(SiteSettingEntity setting)
        => context.Entry(setting).State = EntityState.Modified;
}

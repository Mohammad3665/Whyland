using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Settings;
using CategoryEntity = Whyland.Domain.Model.Catalog.Category.Entities.Category;
using SiteSettingEntity = Whyland.Domain.Model.Settings.SiteSetting.Entities.SiteSetting;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Settings.SiteSetting;

/// <summary>
/// Dapper query repository for the <see cref="SiteSettingEntity"/> aggregate and top-level
/// public footer categories.
/// </summary>
/// <remarks>
/// Every statement is constructed exclusively through <see cref="DapperFluentQueryBuilder{TEntity}"/>
/// so schema names, quoted identifiers, soft-delete guards and parameters remain consistent with
/// the rest of the Infrastructure read layer without hand-written SQL strings.
/// </remarks>
/// <param name="dataSource">
/// The <see cref="NpgsqlDataSource"/> used to open pooled connections to the PostgreSQL database.
/// </param>
public sealed class SiteSettingQueryRepository(NpgsqlDataSource dataSource) : ISiteSettingQueryRepository
{
    #region Constants

    /// <summary>Database schema holding persisted <c>SiteSettings</c> rows.</summary>
    private const string SettingsSchema = SchemaConstants.Settings;

    /// <summary>Database schema holding identity accounts joined for audit display names.</summary>
    private const string IdentitySchema = SchemaConstants.Identity;

    /// <summary>Database schema holding catalog categories rendered in the site footer.</summary>
    private const string CatalogSchema = SchemaConstants.Catalog;

    /// <summary>Alias used when joining the user who last updated a setting row.</summary>
    private const string UpdatedByAlias = "ub";

    /// <summary>Alias used when joining the user who originally created a setting row.</summary>
    private const string CreatedByAlias = "cb";

    /// <summary>
    /// SQL expression selecting the display name (full name or fallback phone number) of the
    /// account that most recently updated — or initially seeded — each setting entry.
    /// </summary>
    private const string LastModifiedByNameExpression = $$"""
        COALESCE(
            NULLIF(TRIM(CONCAT({{UpdatedByAlias}}."FirstName", ' ', {{UpdatedByAlias}}."LastName")), ''),
            {{UpdatedByAlias}}."PhoneNumber",
            NULLIF(TRIM(CONCAT({{CreatedByAlias}}."FirstName", ' ', {{CreatedByAlias}}."LastName")), ''),
            {{CreatedByAlias}}."PhoneNumber")
        """;

    #endregion

    #region Queries

    /// <summary>
    /// Returns every non-deleted setting entry belonging to <paramref name="group"/> along with
    /// the resolved display name of the actor who last modified it.
    /// </summary>
    /// <remarks>
    /// Uses two left joins onto the users table so both newly seeded rows (with only
    /// <c>CreatedBy</c>) and edited rows (with <c>UpdatedBy</c>) resolve cleanly in one pass.
    /// </remarks>
    /// <param name="group">The admin configuration section being viewed or edited.</param>
    /// <param name="ct">A token to cancel the database operation.</param>
    /// <returns>Ordered list of setting records in the requested group.</returns>
    public Task<IReadOnlyList<SiteSettingItemDto>> GetByGroupAsync(
        SettingGroup group,
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<SiteSettingEntity>.Create(
                $"{SettingsSchema}.SiteSettings",
                x => x.Id,
                x => x.Key,
                x => x.Value,
                x => x.Group,
                x => x.DataType,
                x => x.IsPublic,
                x => x.Description,
                x => x.CreatedAt,
                x => x.UpdatedAt)
            .Where(x => x.Group, (int)group)
            .LeftJoin<UserEntity>($"{IdentitySchema}.Users", x => x.UpdatedBy, u => u.Id, UpdatedByAlias)
            .Builder
            .LeftJoin<UserEntity>($"{IdentitySchema}.Users", x => x.CreatedBy, u => u.Id, CreatedByAlias)
            .Builder
            .SelectExpression(LastModifiedByNameExpression, nameof(SiteSettingItemDto.LastModifiedByName))
            .OrderBy(x => x.Id)
            .GetAllAsync<SiteSettingItemDto>(dataSource, ct);

    /// <summary>
    /// Returns all active settings flagged with <see cref="SiteSettingEntity.IsPublic"/> enabled.
    /// </summary>
    /// <remarks>
    /// Soft-delete filtering is applied automatically by <see cref="DapperFluentQueryBuilder{TEntity}"/>
    /// because <see cref="SiteSettingEntity"/> implements <c>ISoftDeletable</c>.
    /// </remarks>
    /// <param name="ct">A token to cancel the database operation.</param>
    /// <returns>All public setting key/value pairs ordered deterministically by identifier.</returns>
    public Task<IReadOnlyList<SiteSettingPublicItemDto>> GetAllPublicAsync(
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<SiteSettingEntity>.Create(
                $"{SettingsSchema}.SiteSettings",
                x => x.Key,
                x => x.Value,
                x => x.Group,
                x => x.DataType)
            .Where(x => x.IsPublic, true)
            .OrderBy(x => x.Id)
            .GetAllAsync<SiteSettingPublicItemDto>(dataSource, ct);

    /// <summary>
    /// Returns up to <see cref="ISiteSettingQueryRepository.MaxFooterCategories"/> active, top-level
    /// course categories (<c>ParentId IS NULL</c>) ordered by display weight for the public site footer navigation.
    /// </summary>
    /// <remarks>
    /// Soft-deleted and inactive categories are excluded so public footer links always point to live
    /// root categories.
    /// </remarks>
    /// <param name="ct">A token to cancel the database operation.</param>
    /// <returns>Ordered list of at most five root category identifiers and display names.</returns>
    public Task<IReadOnlyList<FooterCategoryLinkDto>> GetFooterCategoriesAsync(
        CancellationToken ct = default)
        => DapperFluentQueryBuilder<CategoryEntity>.Create(
                $"{CatalogSchema}.Categories",
                x => x.Id,
                x => x.Name)
            .Where(x => x.IsActive, true)
            .Where(x => x.ParentId, null)
            .OrderBy(x => x.DisplayOrder)
            .TieBreakBy(x => x.Id)
            .Limit(ISiteSettingQueryRepository.MaxFooterCategories)
            .GetAllAsync<FooterCategoryLinkDto>(dataSource, ct);

    #endregion
}

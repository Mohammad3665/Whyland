using Whyland.Infrastructure.Persistence.Queries;
using Whyland.Shared.Dtos.Settings;
using CategoryEntity = Whyland.Domain.Model.Catalog.Category.Entities.Category;
using SiteSettingEntity = Whyland.Domain.Model.Settings.SiteSetting.Entities.SiteSetting;
using UserEntity = Whyland.Domain.Model.Identity.User.Entities.User;

namespace Whyland.Infrastructure.Persistence.Repositories.Settings.SiteSetting;

/// <summary>Dapper query repository for the <see cref="SiteSettingEntity"/> aggregate and top-level public footer categories.</summary>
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

    /// <summary>SQL expression selecting the display name (full name or fallback phone number) of the account that most recently updated — or initially seeded — each setting entry.</summary>
    /// <returns>The resulting value.</returns>
    private const string LastModifiedByNameExpression = $$"""
        COALESCE(
            NULLIF(TRIM(CONCAT({{UpdatedByAlias}}."FirstName", ' ', {{UpdatedByAlias}}."LastName")), ''),
            {{UpdatedByAlias}}."PhoneNumber",
            NULLIF(TRIM(CONCAT({{CreatedByAlias}}."FirstName", ' ', {{CreatedByAlias}}."LastName")), ''),
            {{CreatedByAlias}}."PhoneNumber")
        """;

    #endregion

    #region Queries

    /// <summary>Returns every non-deleted setting entry belonging to <paramref name="group"/> along with the resolved display name of the actor who last modified it.</summary>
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

    /// <summary>Returns all active settings flagged with <see cref="SiteSettingEntity.IsPublic"/> enabled.</summary>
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

    /// <summary>Returns up to <see cref="ISiteSettingQueryRepository.MaxFooterCategories"/> active, top-level course categories (<c>ParentId IS NULL</c>) ordered by display weight for the public site footer navigation.</summary>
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

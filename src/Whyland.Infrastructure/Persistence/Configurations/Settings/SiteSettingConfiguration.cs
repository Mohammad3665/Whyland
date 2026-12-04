using Whyland.Domain.Model.Settings.SiteSetting.Entities;

namespace Whyland.Infrastructure.Persistence.Configurations.Settings;

/// <summary>Maps the editable site configuration entry with its typed value.</summary>
public sealed class SiteSettingConfiguration : IEntityTypeConfiguration<SiteSetting>
{
    /// <summary>Maps <see cref="SiteSetting"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<SiteSetting> builder)
    {
        builder.ToTable("SiteSettings", SchemaConstants.Settings);

        #region Properties

        builder.Property(x => x.Key)
            .IsRequired()
            .HasMaxLength(SiteSetting.MaxKeyLength);

        builder.Property(x => x.Value)
            .HasMaxLength(SiteSetting.MaxValueLength);

        builder.Property(x => x.Group)
            .IsRequired();

        builder.Property(x => x.DataType)
            .IsRequired();

        builder.Property(x => x.IsPublic)
            .HasDefaultValue(false);

        builder.Property(x => x.Description)
            .HasMaxLength(SiteSetting.MaxDescriptionLength);

        #endregion

        #region Indexes

        // Setting keys must be unique; lookups always go through the key
        // Filtered on the soft-delete flag, so a removed setting frees its key for a new one.
        builder.HasIndex(x => x.Key)
            .IsUnique()
            .HasFilter($"\"{nameof(SiteSetting.IsDeleted)}\" = FALSE");

        builder.HasIndex(x => x.Group);

        #endregion
    }
}

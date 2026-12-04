namespace Whyland.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Maps a system role that can be assigned both users and permissions.</summary>
public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    /// <summary>Maps <see cref="Role"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles", SchemaConstants.Identity);

        #region Properties

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Role.MaxNameLength);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(Role.MaxTitleLength);

        #endregion

        #region Indexes

        // Filtered on the soft-delete flag, so a removed role frees its name for a new one.
        builder.HasIndex(x => x.Name)
            .IsUnique()
            .HasFilter($"\"{nameof(Role.IsDeleted)}\" = FALSE");

        #endregion

        #region Relations

        builder.HasMany(x => x.UserRoles)
            .WithOne(x => x.Role)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.RolePermissions)
            .WithOne(x => x.Role)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

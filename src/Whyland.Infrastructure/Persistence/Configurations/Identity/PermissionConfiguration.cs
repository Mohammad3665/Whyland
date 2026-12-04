namespace Whyland.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Maps an authorization permission with its unique key.</summary>
public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    /// <summary>Maps <see cref="Permission"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions", SchemaConstants.Identity);

        #region Properties

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Permission.MaxNameLength);

        builder.Property(x => x.Key)
            .IsRequired()
            .HasMaxLength(Permission.MaxKeyLength);

        #endregion

        #region Indexes

        // Filtered on the soft-delete flag, so a removed permission frees its key for a new one.
        builder.HasIndex(x => x.Key)
            .IsUnique()
            .HasFilter($"\"{nameof(Permission.IsDeleted)}\" = FALSE");

        #endregion

        #region Relations

        builder.HasMany(x => x.RolePermissions)
            .WithOne(x => x.Permission)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

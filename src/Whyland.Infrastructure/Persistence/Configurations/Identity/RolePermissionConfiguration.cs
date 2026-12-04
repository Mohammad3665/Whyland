namespace Whyland.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Maps the many-to-many assignment of permissions to roles.</summary>
public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    /// <summary>Maps <see cref="RolePermission"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions", SchemaConstants.Identity);

        #region Keys

        // Duplicate permission assignments must not be allowed
        builder.HasKey(x => new { x.RoleId, x.PermissionId });

        #endregion
    }
}

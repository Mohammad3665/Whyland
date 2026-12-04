namespace Whyland.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Maps the many-to-many assignment of roles to users.</summary>
public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    /// <summary>Maps <see cref="UserRole"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles", SchemaConstants.Identity);

        #region Keys

        // Duplicate user/role assignments must not be allowed
        builder.HasKey(x => new { x.UserId, x.RoleId });

        #endregion
    }
}

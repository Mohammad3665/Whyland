namespace Whyland.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Maps the extended customer profile attached to a user one-to-one.</summary>
public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    /// <summary>Maps <see cref="UserProfile"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("UserProfiles", SchemaConstants.Identity);

        #region Properties

        builder.Property(x => x.Avatar)
            .HasMaxLength(UserProfile.MaxAvatarLength);

        #endregion

        #region Indexes

        builder.HasIndex(x => x.UserId)
            .IsUnique();

        #endregion
    }
}

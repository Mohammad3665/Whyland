namespace Whyland.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Maps the application user with its unique credentials and authentication relations.</summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <summary>Maps <see cref="User"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", SchemaConstants.Identity);

        #region Properties

        builder.Property(x => x.FirstName)
            .IsRequired()
            .HasMaxLength(User.MaxFirstNameLength);

        builder.Property(x => x.LastName)
            .IsRequired()
            .HasMaxLength(User.MaxLastNameLength);

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(User.MaxPhoneNumberLength);

        builder.Property(x => x.Email)
            .HasMaxLength(User.MaxEmailLength);

        builder.Property(x => x.PasswordHash)
            .HasMaxLength(User.MaxPasswordHashLength);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        #endregion

        #region Indexes

        // Unique when present - partial unique indexes for nullable columns in PostgreSQL.
        // An account is never soft-deleted (disabling is the supported state change), so unlike the
        // other aggregates there is no deletion flag to keep out of the uniqueness check.
        builder.HasIndex(x => x.PhoneNumber)
            .IsUnique()
            .HasFilter($"\"{nameof(User.PhoneNumber)}\" IS NOT NULL");

        builder.HasIndex(x => x.Email)
            .IsUnique()
            .HasFilter($"\"{nameof(User.Email)}\" IS NOT NULL");

        builder.HasIndex(x => x.IsActive);

        #endregion

        #region Relations

        builder.HasOne(x => x.Profile)
            .WithOne(p => p.User)
            .HasForeignKey<UserProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.InstructorProfile)
            .WithOne(i => i.User)
            .HasForeignKey<InstructorProfile>(i => i.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.UserRoles)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

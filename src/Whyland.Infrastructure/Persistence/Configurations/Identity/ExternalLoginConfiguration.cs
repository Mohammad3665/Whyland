namespace Whyland.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Maps the external (social) login link between a user account and an external provider.</summary>
public sealed class ExternalLoginConfiguration : IEntityTypeConfiguration<ExternalLogin>
{
    /// <summary>Maps <see cref="ExternalLogin"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<ExternalLogin> builder)
    {
        builder.ToTable("ExternalLogins", SchemaConstants.Identity);

        #region Properties

        builder.Property(x => x.Provider)
            .IsRequired()
            .HasMaxLength(ExternalLogin.MaxProviderLength);

        builder.Property(x => x.ProviderKey)
            .IsRequired()
            .HasMaxLength(ExternalLogin.MaxProviderKeyLength);

        #endregion

        #region Keys

        builder.HasKey(x => x.Id);

        #endregion

        #region Indexes

        // A provider must never hand out the same subject twice
        builder.HasIndex(x => new { x.Provider, x.ProviderKey })
            .IsUnique();

        builder.HasIndex(x => x.UserId);

        #endregion

        #region Relations

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

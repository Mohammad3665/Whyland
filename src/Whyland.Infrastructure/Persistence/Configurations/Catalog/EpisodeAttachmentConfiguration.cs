namespace Whyland.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Maps the downloadable file attachment that belongs to a course episode.</summary>
public sealed class EpisodeAttachmentConfiguration : IEntityTypeConfiguration<EpisodeAttachment>
{
    /// <summary>Maps <see cref="EpisodeAttachment"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<EpisodeAttachment> builder)
    {
        builder.ToTable("EpisodeAttachments", SchemaConstants.Catalog);

        #region Properties

        builder.Property(x => x.FileName)
            .IsRequired()
            .HasMaxLength(EpisodeAttachment.MaxFileNameLength);

        builder.Property(x => x.StoragePath)
            .IsRequired()
            .HasMaxLength(EpisodeAttachment.MaxStoragePathLength);

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(EpisodeAttachment.MaxContentTypeLength);

        #endregion
    }
}

namespace Whyland.Infrastructure.Persistence.Configurations.Support;

/// <summary>Maps <see cref="TicketAttachment"/> to <c>support.TicketAttachments</c>.</summary>
public sealed class TicketAttachmentConfiguration : IEntityTypeConfiguration<TicketAttachment>
{
    /// <summary>Configures table, file metadata columns, and message lookup index.</summary>
    /// <param name="builder">Entity type builder.</param>
    public void Configure(EntityTypeBuilder<TicketAttachment> builder)
    {
        builder.ToTable("TicketAttachments", SchemaConstants.Support);

        #region Properties

        builder.Property(x => x.FileName)
            .IsRequired()
            .HasMaxLength(TicketAttachment.MaxFileNameLength);

        builder.Property(x => x.StoragePath)
            .IsRequired()
            .HasMaxLength(TicketAttachment.MaxStoragePathLength);

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(TicketAttachment.MaxContentTypeLength);

        builder.Property(x => x.Size)
            .IsRequired();

        #endregion

        #region Indexes

        builder.HasIndex(x => x.MessageId);

        #endregion
    }
}

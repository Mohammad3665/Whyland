namespace Whyland.Infrastructure.Persistence.Configurations.Support;

/// <summary>Maps <see cref="TicketMessage"/> to <c>support.TicketMessages</c>.</summary>
public sealed class TicketMessageConfiguration : IEntityTypeConfiguration<TicketMessage>
{
    /// <summary>Configures table, columns, chronological thread index, and relations.</summary>
    /// <param name="builder">Entity type builder.</param>
    public void Configure(EntityTypeBuilder<TicketMessage> builder)
    {
        builder.ToTable("TicketMessages", SchemaConstants.Support);

        #region Properties

        builder.Property(x => x.Type)
            .IsRequired()
            .HasDefaultValue(TicketMessageType.Reply);

        builder.Property(x => x.IsStaff)
            .IsRequired();

        builder.Property(x => x.Body)
            .IsRequired()
            .HasMaxLength(TicketMessage.MaxBodyLength);

        builder.Metadata
            .FindNavigation(nameof(TicketMessage.Attachments))
            ?.SetPropertyAccessMode(PropertyAccessMode.Field);

        #endregion

        #region Indexes

        builder.HasIndex(x => new { x.TicketId, x.CreatedAt });

        #endregion

        #region Relations

        builder.HasOne(x => x.Author)
            .WithMany()
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Attachments)
            .WithOne(x => x.Message)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

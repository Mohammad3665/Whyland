using Microsoft.EntityFrameworkCore.Metadata;

namespace Whyland.Infrastructure.Persistence.Configurations.Support;

/// <summary>Maps the <see cref="Ticket"/> aggregate root to <c>support.Tickets</c>.</summary>
public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    /// <summary>Configures table, sequence-generated ticket number, closed-state check constraint, indexes, and relations.</summary>
    /// <param name="builder">Entity type builder.</param>
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets", SchemaConstants.Support, table =>
        {
            table.HasCheckConstraint(
                "CK_Tickets_ClosedStatusMatchesClosedAt",
                "(\"Status\" = 4) = (\"ClosedAt\" IS NOT NULL)");
        });

        #region Properties

        var numberProperty = builder.Property(x => x.Number)
            .IsRequired()
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql("nextval('support.\"TicketNumbers\"')");

        numberProperty.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        builder.Property(x => x.Subject)
            .IsRequired()
            .HasMaxLength(Ticket.MaxSubjectLength);

        builder.Property(x => x.Priority)
            .IsRequired()
            .HasDefaultValue(TicketPriority.Normal);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue(TicketStatus.Open);

        builder.Property(x => x.LastMessageAt)
            .IsRequired();

        builder.Metadata
            .FindNavigation(nameof(Ticket.Messages))
            ?.SetPropertyAccessMode(PropertyAccessMode.Field);

        #endregion

        #region Indexes

        builder.HasIndex(x => x.Number)
            .IsUnique();

        builder.HasIndex(x => new { x.UserId, x.LastMessageAt })
            .IsDescending(false, true);

        builder.HasIndex(x => new { x.Status, x.Priority, x.LastMessageAt })
            .IsDescending(false, true, false);

        builder.HasIndex(x => x.DepartmentId);

        builder.HasIndex(x => x.TopicId);

        #endregion

        #region Relations

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Department)
            .WithMany(x => x.Tickets)
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Topic)
            .WithMany(x => x.Tickets)
            .HasForeignKey(x => x.TopicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Messages)
            .WithOne(x => x.Ticket)
            .HasForeignKey(x => x.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

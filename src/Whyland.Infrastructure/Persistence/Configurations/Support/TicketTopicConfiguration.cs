namespace Whyland.Infrastructure.Persistence.Configurations.Support;

/// <summary>Maps <see cref="TicketTopic"/> to <c>support.TicketTopics</c>.</summary>
public sealed class TicketTopicConfiguration : IEntityTypeConfiguration<TicketTopic>
{
    /// <summary>Configures table, columns, per-department unique title index, and foreign key to <see cref="TicketDepartment"/>.</summary>
    /// <param name="builder">Entity type builder.</param>
    public void Configure(EntityTypeBuilder<TicketTopic> builder)
    {
        builder.ToTable("TicketTopics", SchemaConstants.Support);

        #region Properties

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(TicketTopic.MaxTitleLength);

        builder.Property(x => x.Priority)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        #endregion

        #region Indexes

        builder.HasIndex(x => new { x.DepartmentId, x.Title })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.HasIndex(x => new { x.DepartmentId, x.IsActive, x.DisplayOrder });

        #endregion

        #region Relations

        builder.HasOne(x => x.Department)
            .WithMany(x => x.Topics)
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        #endregion
    }
}

namespace Whyland.Infrastructure.Persistence.Configurations.Support;

/// <summary>Maps <see cref="TicketDepartment"/> to <c>support.TicketDepartments</c>.</summary>
public sealed class TicketDepartmentConfiguration : IEntityTypeConfiguration<TicketDepartment>
{
    /// <summary>Configures table, columns, filtered unique name index, and active display ordering index.</summary>
    /// <param name="builder">Entity type builder.</param>
    public void Configure(EntityTypeBuilder<TicketDepartment> builder)
    {
        builder.ToTable("TicketDepartments", SchemaConstants.Support);

        #region Properties

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(TicketDepartment.MaxNameLength);

        builder.Property(x => x.Description)
            .HasMaxLength(TicketDepartment.MaxDescriptionLength);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        #endregion

        #region Indexes

        builder.HasIndex(x => x.Name)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = FALSE");

        builder.HasIndex(x => new { x.IsActive, x.DisplayOrder });

        #endregion
    }
}

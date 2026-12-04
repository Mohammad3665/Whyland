namespace Whyland.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Maps a per-course FAQ item shown on the course page.</summary>
public sealed class CourseFaqConfiguration : IEntityTypeConfiguration<CourseFaq>
{
    /// <summary>Maps <see cref="CourseFaq"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<CourseFaq> builder)
    {
        builder.ToTable("CourseFaqs", SchemaConstants.Catalog);

        #region Properties

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(CourseFaq.MaxTitleLength);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        #endregion

        #region Indexes

        // FAQ items must be displayed by DisplayOrder
        builder.HasIndex(x => new { x.CourseId, x.DisplayOrder });

        #endregion
    }
}

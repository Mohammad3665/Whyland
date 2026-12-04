namespace Whyland.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Maps the course aggregate root with its display, pricing and publication metadata.</summary>
public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    /// <summary>Maps <see cref="Course"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses", SchemaConstants.Catalog);

        #region Properties

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Course.MaxNameLength);

        builder.Property(x => x.LatinName)
            .IsRequired()
            .HasMaxLength(Course.MaxLatinNameLength);

        builder.Property(x => x.ShortDescription)
            .IsRequired()
            .HasMaxLength(Course.MaxShortDescriptionLength);

        builder.Property(x => x.Slug)
            .IsRequired()
            .HasMaxLength(Course.MaxSlugLength);

        builder.Property(x => x.MainImage)
            .HasMaxLength(Course.MaxMainImageLength);

        // Decimal-compatible money type; float/double are forbidden for money
        builder.Property(x => x.Price)
            .HasPrecision(18, 2);

        builder.Property(x => x.DiscountValue)
            .HasPrecision(18, 2);

        #endregion

        #region Indexes

        // Filtered on the soft-delete flag, so a removed course frees its slug for a new one.
        builder.HasIndex(x => x.Slug)
            .IsUnique()
            .HasFilter($"\"{nameof(Course.IsDeleted)}\" = FALSE");

        builder.HasIndex(x => x.DisplayStatus);

        builder.HasIndex(x => x.IsFeatured);

        builder.HasIndex(x => x.IsAmazing);

        #endregion

        #region Relations

        builder.HasMany(x => x.CourseCategories)
            .WithOne(x => x.Course)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.CourseInstructors)
            .WithOne(x => x.Course)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Sections)
            .WithOne(x => x.Course)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.CourseFaqs)
            .WithOne(x => x.Course)
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

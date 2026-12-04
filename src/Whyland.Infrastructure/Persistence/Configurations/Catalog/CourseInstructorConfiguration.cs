namespace Whyland.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Maps the link between a course and its instructor profiles.</summary>
public sealed class CourseInstructorConfiguration : IEntityTypeConfiguration<CourseInstructor>
{
    /// <summary>Maps <see cref="CourseInstructor"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<CourseInstructor> builder)
    {
        builder.ToTable("CourseInstructors", SchemaConstants.Catalog);

        #region Keys

        builder.HasKey(x => new { x.CourseId, x.InstructorProfileId });

        #endregion
    }
}

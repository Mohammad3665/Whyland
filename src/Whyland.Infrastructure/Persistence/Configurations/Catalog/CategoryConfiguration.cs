namespace Whyland.Infrastructure.Persistence.Configurations.Catalog;

/// <summary>Maps the hierarchical course category entity.</summary>
public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    /// <summary>Maps <see cref="Category"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories", SchemaConstants.Catalog);

        #region Properties

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(Category.MaxNameLength);

        builder.Property(x => x.LatinName)
            .IsRequired()
            .HasMaxLength(Category.MaxLatinNameLength);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        #endregion

        #region Relations

        // Deleting a category referenced as a parent must not orphan its children
        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        #endregion
    }
}

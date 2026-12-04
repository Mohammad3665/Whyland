using Whyland.Domain.Model.Content.Faq.Entities;

namespace Whyland.Infrastructure.Persistence.Configurations.Content;

/// <summary>Maps the standalone FAQ item shown in the general-purpose FAQ section.</summary>
public sealed class FaqConfiguration : IEntityTypeConfiguration<Faq>
{
    /// <summary>Maps <see cref="Faq"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<Faq> builder)
    {
        builder.ToTable("Faqs", SchemaConstants.Content);

        #region Properties

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(Faq.MaxTitleLength);

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(Faq.MaxDescriptionLength);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        #endregion

        #region Indexes

        // FAQs are always rendered in DisplayOrder
        builder.HasIndex(x => x.DisplayOrder);

        #endregion
    }
}

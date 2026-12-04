using Whyland.Domain.Model.Interactions.Comment.Entities;

namespace Whyland.Infrastructure.Persistence.Configurations.Interactions;

/// <summary>Maps a comment and enforces the rule the whole feature rests on: a row belongs to exactly one target, a course or a blog post.</summary>
public sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    /// <summary>Maps <see cref="Comment"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments", SchemaConstants.Interactions, table =>
        {
            // course_id XOR post_id: one is always set and the other is always null. The database
            // refuses both or neither, so no handler bug can leave a comment without a page.
            table.HasCheckConstraint(
                "CK_Comments_CourseXorBlogPost",
                "(\"CourseId\" IS NULL) <> (\"BlogPostId\" IS NULL)");
        });

        #region Properties

        builder.Property(x => x.Body)
            .IsRequired()
            .HasMaxLength(Comment.MaxBodyLength);

        #endregion

        #region Indexes

        // The public page reads one target's comments newest first.
        builder.HasIndex(x => new { x.CourseId, x.CreatedAt });
        builder.HasIndex(x => new { x.BlogPostId, x.CreatedAt });

        // Replies are grouped under their parent.
        builder.HasIndex(x => x.ParentId);

        // The admin list is ordered by time.
        builder.HasIndex(x => x.CreatedAt);

        #endregion

        #region Relations

        // The target rows stay intact while comments reference them.
        builder.HasOne(x => x.Course)
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.BlogPost)
            .WithMany()
            .HasForeignKey(x => x.BlogPostId)
            .OnDelete(DeleteBehavior.Restrict);

        // Deleting a parent comment must not silently delete the conversation under it.
        builder.HasOne(x => x.Parent)
            .WithMany()
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Comments are personal data of the author: closing the account removes them.
        builder.HasOne(x => x.Author)
            .WithMany()
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Cascade);

        #endregion
    }
}

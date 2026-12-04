using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Metadata;
using Whyland.Domain.Common.Primitives;
using Whyland.Domain.Model.Interactions.Comment.Entities;
using Whyland.Domain.Model.Interactions.FavoriteCourse.Entities;
using Whyland.Domain.Model.Settings.SiteSetting.Entities;
using Whyland.Domain.Model.Content.Faq.Entities;
using Whyland.Domain.Model.Content.Faq.Identifiers;
using Whyland.Infrastructure.Extensions;

namespace Whyland.Infrastructure.Persistence.Context;

/// <summary>The application's EF Core DbContext.</summary>
public class WhylandDbContext(DbContextOptions<WhylandDbContext> options)
    : DbContext(options)
{
    /// <summary>Registered application users.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<User> Users => Set<User>();
    /// <summary>Customer-facing profile data attached one-to-one to a user.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    /// <summary>Instructor profile data attached one-to-one to a user.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<InstructorProfile> InstructorProfiles => Set<InstructorProfile>();
    /// <summary>One-time password codes issued for verification flows.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<OtpRequest> OtpRequests => Set<OtpRequest>();
    /// <summary>External (social) login identities linked to a user.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    /// <summary>System roles assignable to users and permissions.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Role> Roles => Set<Role>();
    /// <summary>Fine-grained authorization permissions with unique keys.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Permission> Permissions => Set<Permission>();
    /// <summary>Links between users and their assigned roles.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    /// <summary>Links between roles and their granted permissions.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    /// <summary>Hierarchical categories used to organize courses.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Category> Categories => Set<Category>();
    /// <summary>Buyable course aggregate roots.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Course> Courses => Set<Course>();
    /// <summary>Links between courses and categories.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<CourseCategory> CourseCategories => Set<CourseCategory>();
    /// <summary>Links between courses and their instructors.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<CourseInstructor> CourseInstructors => Set<CourseInstructor>();
    /// <summary>Sections that group a course's episodes in display order.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<CourseSection> CourseSections => Set<CourseSection>();
    /// <summary>Playable video episodes inside course sections.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Episode> Episodes => Set<Episode>();
    /// <summary>Downloadable file attachments belonging to an episode.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<EpisodeAttachment> EpisodeAttachments => Set<EpisodeAttachment>();
    /// <summary>FAQ items shown on a course page.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<CourseFaq> CourseFaqs => Set<CourseFaq>();
    /// <summary>Course orders placed by users.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Order> Orders => Set<Order>();
    /// <summary>Purchasable course lines inside an order.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    /// <summary>Printable purchase invoices with customer/money snapshots.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Invoice> Invoices => Set<Invoice>();
    /// <summary>Invoiced course lines with price snapshots.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    /// <summary>Payment attempts against an order.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Payment> Payments => Set<Payment>();
    /// <summary>Discount coupons applicable to orders.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Coupon> Coupons => Set<Coupon>();
    /// <summary>Purchase records granting a user permanent access to a course.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<UserCourse> UserCourses => Set<UserCourse>();
    /// <summary>Per-user playback progress of a single episode.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<UserEpisodeProgress> UserEpisodeProgresses => Set<UserEpisodeProgress>();
    /// <summary>Blog posts published by authors.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    /// <summary>Hierarchical categories organizing blog posts.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<BlogCategory> BlogCategories => Set<BlogCategory>();
    /// <summary>User favorites ("wishlist") linking users to courses.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<FavoriteCourse> FavoriteCourses => Set<FavoriteCourse>();
    /// <summary>Comments written on a course or on a blog post.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Comment> Comments => Set<Comment>();
    /// <summary>Editable site configuration entries, keyed by name.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
    /// <summary>Standalone FAQ items shown in the general-purpose FAQ section.</summary>
    /// <returns>The resulting value.</returns>
    public DbSet<Faq> Faqs => Set<Faq>();

    /// <summary>Composes entity mappings from the configuration classes in this assembly and applies the global soft-delete query filter to every ISoftDeletable entity type.</summary>
    /// <param name="modelBuilder">The model builder used to shape the persistence model.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // All table, property, key, index and relation mapping comes from the
        // configuration classes in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WhylandDbContext).Assembly);

        // Soft-deleted entities must not be returned by ordinary queries:
        // global query filters are applied automatically for every ISoftDeletable entity type.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.IsOwned()) continue;
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType)) continue;

            var filter = BuildSoftDeleteFilter(entityType.ClrType);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }

        RestoreStronglyTypedKeyGeneration(modelBuilder);
    }

    /// <summary>Registers the strong-typed identifier conventions for the whole model.</summary>
    /// <param name="configurationBuilder">The builder for the model conventions.</param>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.ConfigureStronglyTypedIds(typeof(FaqId).Assembly);
    }

    /// <summary>Gives a wrapped primary key the value generation the provider would have given the raw column type.</summary>
    /// <param name="modelBuilder">The builder holding the model being composed.</param>
    private static void RestoreStronglyTypedKeyGeneration(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.IsOwned()) continue;

            var key = entityType.FindPrimaryKey();
            if (key is null) continue;

            foreach (var property in key.Properties)
            {
                if (property.IsForeignKey()) continue;

                // The unwrapped type is the one the provider was going to look at; when nothing
                // changed, this key never was an identifier and the convention already handled it.
                var raw = StronglyTypedIds.Unwrap(property.ClrType);
                if (raw == property.ClrType) continue;

                property.ValueGenerated = ValueGenerated.OnAdd;

                if (raw == typeof(long) || raw == typeof(int))
                    property.SetAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);
            }
        }
    }

    /// <summary>Builds the expression <c>e =&gt; e.IsDeleted == false</c> for the given entity type.</summary>
    /// <param name="clrType">The CLR entity type to filter.</param>
    /// <returns>The lambda expression used as the global query filter.</returns>
    private static LambdaExpression BuildSoftDeleteFilter(Type clrType)
    {
        var parameter = Expression.Parameter(clrType, "e");
        var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
        var body = Expression.Equal(property, Expression.Constant(false));
        return Expression.Lambda(body, parameter);
    }
}

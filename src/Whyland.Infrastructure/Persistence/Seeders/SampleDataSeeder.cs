using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Hosting;
using Whyland.Application.Common.Options;
using Whyland.Domain.Model.Commerce.Invoice.ValueObjects;
using Whyland.Domain.Model.Commerce.Order.ValueObjects;
using Whyland.Domain.Model.Interactions.Comment.Entities;
using Whyland.Domain.Model.Interactions.Comment.Identifiers;
using Whyland.Domain.Model.Support.Ticket.Entities;
using Whyland.Domain.Model.Support.Ticket.Enums;
using Whyland.Infrastructure.Persistence.Seeders.Models;
using Whyland.Shared.Constants;

namespace Whyland.Infrastructure.Persistence.Seeders;

/// <summary>Reads realistic sample data from the configured JSON file and populates every business entity idempotently when <see cref="DataSeedingOptions.Enabled"/> is <see langword="true"/>.</summary>
public static class SampleDataSeeder
{
    /// <summary>JSON serializer options supporting case-insensitive property names and string-serialized enums.</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Seeds all sample entities from JSON when <see cref="DataSeedingOptions.Enabled"/> is enabled.</summary>
    /// <param name="context">The application EF Core database context.</param>
    /// <param name="options">Configuration controlling whether and from which JSON file to seed.</param>
    /// <param name="passwordHasher">Password hashing service used for seeded user accounts.</param>
    /// <param name="environment">Host environment used to resolve relative JSON paths.</param>
    /// <param name="logger">Logger reporting seeding progress and missing-file warnings.</param>
    /// <param name="ct">A token to cancel the asynchronous database operations.</param>
    /// <returns>A task representing the asynchronous seeding operation.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the operation is not valid in the current state.</exception>
    public static async Task SeedSampleDataAsync(
        this WhylandDbContext context,
        DataSeedingOptions options,
        IPasswordHashService passwordHasher,
        IHostEnvironment environment,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (!options.Enabled)
        {
            logger.LogDebug("JSON sample data seeding is disabled via configuration.");
            return;
        }

        var jsonPath = ResolveJsonFilePath(options.JsonFilePath, environment);
        if (jsonPath is null)
        {
            logger.LogWarning(
                "Data seeding is enabled, but seed JSON file '{ConfiguredPath}' could not be found.",
                options.JsonFilePath);
            return;
        }

        var seedData = await LoadSeedDataAsync(jsonPath, ct);
        if (seedData is null)
        {
            logger.LogWarning("Seed JSON file '{JsonPath}' deserialized to null; skipping sample seeding.", jsonPath);
            return;
        }

        logger.LogInformation("Starting JSON sample data seeding from '{JsonPath}'...", jsonPath);

        var roles = await context.Roles
            .Where(r => r.Name == RoleNames.User || r.Name == RoleNames.Instructor)
            .ToDictionaryAsync(r => r.Name, StringComparer.Ordinal, ct);

        var userRoleId = roles.GetValueOrDefault(RoleNames.User)?.Id
            ?? throw new InvalidOperationException("System role 'User' must be seeded before sample data.");
        var instructorRoleId = roles.GetValueOrDefault(RoleNames.Instructor)?.Id
            ?? throw new InvalidOperationException("System role 'Instructor' must be seeded before sample data.");

        var passwordHash = passwordHasher.Hash(
            string.IsNullOrWhiteSpace(seedData.DefaultPassword) ? "Whyland@1234" : seedData.DefaultPassword);

        var utcNow = DateTime.UtcNow;

        var usersByKey = await SeedUsersAsync(context, seedData.Users, passwordHash, userRoleId, ct);
        var instructorsByKey = await SeedInstructorProfilesAsync(context, seedData.InstructorProfiles, usersByKey, instructorRoleId, ct);
        var categoriesByKey = await SeedCategoriesAsync(context, seedData.Categories, ct);
        var coursesByKey = await SeedCoursesAsync(context, seedData.Courses, categoriesByKey, instructorsByKey, ct);
        var sectionsByKey = await SeedCourseSectionsAsync(context, seedData.CourseSections, coursesByKey, ct);
        var episodesByKey = await SeedEpisodesAsync(context, seedData.Episodes, sectionsByKey, ct);

        await SeedEpisodeAttachmentsAsync(context, seedData.EpisodeAttachments, episodesByKey, ct);
        await SeedCourseFaqsAsync(context, seedData.CourseFaqs, coursesByKey, ct);

        var blogCategoriesByKey = await SeedBlogCategoriesAsync(context, seedData.BlogCategories, ct);
        var blogPostsByKey = await SeedBlogPostsAsync(context, seedData.BlogPosts, usersByKey, blogCategoriesByKey, ct);

        await SeedFaqsAsync(context, seedData.Faqs, ct);

        var couponsByKey = await SeedCouponsAsync(context, seedData.Coupons, utcNow, ct);
        var ordersByKey = await SeedOrdersAsync(context, seedData.Orders, usersByKey, coursesByKey, couponsByKey, utcNow, ct);
        var paymentsByKey = await SeedPaymentsAsync(context, seedData.Payments, ordersByKey, utcNow, ct);

        await SeedInvoicesAsync(context, seedData.Invoices, ordersByKey, paymentsByKey, usersByKey, coursesByKey, utcNow, ct);
        await SeedUserCoursesAsync(context, seedData.UserCourses, usersByKey, coursesByKey, ordersByKey, utcNow, ct);
        await SeedUserEpisodeProgressesAsync(context, seedData.UserEpisodeProgresses, usersByKey, episodesByKey, utcNow, ct);
        await SeedFavoriteCoursesAsync(context, seedData.FavoriteCourses, usersByKey, coursesByKey, ct);
        await SeedCommentsAsync(context, seedData.Comments, usersByKey, coursesByKey, blogPostsByKey, ct);
        await SeedTicketsAsync(context, seedData.Tickets, usersByKey, utcNow, ct);

        logger.LogInformation("Completed JSON sample data seeding successfully.");
    }

    #region Tier seeders

    /// <summary>Seeds user accounts, one-to-one user profiles, and base <see cref="RoleNames.User"/> memberships.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">User seed definitions.</param>
    /// <param name="passwordHash">Pre-computed password hash applied to newly created accounts.</param>
    /// <param name="defaultRoleId">The system identifier for the ordinary user role.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic user key to its tracked <see cref="User"/> entity.</returns>
    private static async Task<Dictionary<string, User>> SeedUsersAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedUserModel> items,
        string passwordHash,
        RoleId defaultRoleId,
        CancellationToken ct)
    {
        var phones = items.Where(x => !string.IsNullOrWhiteSpace(x.PhoneNumber)).Select(x => x.PhoneNumber.Trim()).ToHashSet(StringComparer.Ordinal);
        var emails = items.Where(x => !string.IsNullOrWhiteSpace(x.Email)).Select(x => x.Email.Trim().ToLowerInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingUsers = await context.Users
            .IgnoreQueryFilters()
            .Where(u => (u.PhoneNumber != null && phones.Contains(u.PhoneNumber))
                     || (u.Email != null && emails.Contains(u.Email)))
            .ToListAsync(ct);

        var byPhone = existingUsers.Where(u => u.PhoneNumber is not null).ToDictionary(u => u.PhoneNumber!, StringComparer.Ordinal);
        var byEmail = existingUsers.Where(u => u.Email is not null).ToDictionary(u => u.Email!, StringComparer.OrdinalIgnoreCase);

        var map = new Dictionary<string, User>(StringComparer.Ordinal);
        var addedUsers = new List<(User User, SeedUserModel Model)>();

        foreach (var item in items)
        {
            var normalizedEmail = item.Email.Trim().ToLowerInvariant();
            var normalizedPhone = item.PhoneNumber.Trim();

            if (byPhone.TryGetValue(normalizedPhone, out var existing) || byEmail.TryGetValue(normalizedEmail, out existing))
            {
                map[item.Key] = existing;
                continue;
            }

            var created = EnsureCreated(
                User.Create(item.FirstName, item.LastName, normalizedPhone, normalizedEmail, passwordHash, item.IsActive),
                nameof(User),
                item.Key);

            context.Users.Add(created);
            map[item.Key] = created;
            addedUsers.Add((created, item));
        }

        if (addedUsers.Count > 0)
            await context.SaveChangesAsync(ct);

        var trackedUserIds = map.Values.Select(u => u.Id).ToHashSet();
        var existingProfileUserIds = await context.UserProfiles
            .Where(p => trackedUserIds.Contains(p.UserId))
            .Select(p => p.UserId)
            .ToHashSetAsync(ct);

        var existingRoleUserIds = await context.UserRoles
            .Where(ur => ur.RoleId == defaultRoleId && trackedUserIds.Contains(ur.UserId))
            .Select(ur => ur.UserId)
            .ToHashSetAsync(ct);

        var profileOrRoleAdded = false;

        foreach (var item in items)
        {
            var user = map[item.Key];

            if (!existingProfileUserIds.Contains(user.Id))
            {
                var profile = EnsureCreated(UserProfile.Create(user.Id), nameof(UserProfile), item.Key);
                if (item.BirthDate is not null || item.Gender is not null)
                    EnsureApplied(profile.UpdatePersonal(item.BirthDate, item.Gender), nameof(UserProfile), item.Key);
                if (!string.IsNullOrWhiteSpace(item.Avatar))
                    EnsureApplied(profile.SetAvatarByOwner(item.Avatar), nameof(UserProfile), item.Key);

                context.UserProfiles.Add(profile);
                existingProfileUserIds.Add(user.Id);
                profileOrRoleAdded = true;
            }

            if (!existingRoleUserIds.Contains(user.Id))
            {
                context.UserRoles.Add(UserRole.Create(user.Id, defaultRoleId));
                existingRoleUserIds.Add(user.Id);
                profileOrRoleAdded = true;
            }
        }

        if (profileOrRoleAdded)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds instructor profiles and assigns the <see cref="RoleNames.Instructor"/> role to their users.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Instructor profile seed definitions.</param>
    /// <param name="usersByKey">Previously resolved users keyed by JSON symbolic key.</param>
    /// <param name="instructorRoleId">The system identifier for the instructor role.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic instructor key to its <see cref="InstructorProfile"/> entity.</returns>
    private static async Task<Dictionary<string, InstructorProfile>> SeedInstructorProfilesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedInstructorProfileModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        RoleId instructorRoleId,
        CancellationToken ct)
    {
        var userIds = items.Select(i => usersByKey[i.UserKey].Id).ToHashSet();

        var existingByUserId = await context.InstructorProfiles
            .IgnoreQueryFilters()
            .Where(ip => userIds.Contains(ip.UserId))
            .ToDictionaryAsync(ip => ip.UserId, ct);

        var existingInstructorRoles = await context.UserRoles
            .Where(ur => ur.RoleId == instructorRoleId && userIds.Contains(ur.UserId))
            .Select(ur => ur.UserId)
            .ToHashSetAsync(ct);

        var map = new Dictionary<string, InstructorProfile>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var user = usersByKey[item.UserKey];

            if (!existingByUserId.TryGetValue(user.Id, out var profile))
            {
                profile = EnsureCreated(
                    InstructorProfile.Create(
                        user.Id,
                        item.Bio,
                        item.Biography,
                        item.Specialization,
                        item.Website,
                        item.LinkedIn,
                        item.Instagram,
                        item.ShebaNumber,
                        item.BankAccountNumber),
                    nameof(InstructorProfile),
                    item.Key);

                if (!string.IsNullOrWhiteSpace(item.ProfileImage))
                    EnsureApplied(profile.SetProfileImage(item.ProfileImage), nameof(InstructorProfile), item.Key);

                context.InstructorProfiles.Add(profile);
                existingByUserId[user.Id] = profile;
                changed = true;
            }

            if (!existingInstructorRoles.Contains(user.Id))
            {
                context.UserRoles.Add(UserRole.Create(user.Id, instructorRoleId));
                existingInstructorRoles.Add(user.Id);
                changed = true;
            }

            map[item.Key] = profile;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds course categories iteratively by hierarchy level so parent identifiers exist prior to children.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Category seed definitions.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic category key to its <see cref="Category"/> entity.</returns>
    private static async Task<Dictionary<string, Category>> SeedCategoriesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedCategoryModel> items,
        CancellationToken ct)
    {
        var existingAll = await context.Categories
            .IgnoreQueryFilters()
            .ToListAsync(ct);

        return await SeedHierarchyAsync<SeedCategoryModel, Category>(
            context,
            items,
            item => item.Key,
            item => item.ParentKey,
            (item, parent) =>
            {
                var parentId = parent?.Id;
                var trimmedLatin = item.LatinName.Trim();

                var existing = existingAll.FirstOrDefault(c =>
                    string.Equals(c.LatinName, trimmedLatin, StringComparison.OrdinalIgnoreCase)
                    && c.ParentId == parentId);

                if (existing is not null)
                    return existing;

                existing = EnsureCreated(
                    Category.Create(item.Name, item.LatinName, item.DisplayOrder, parentId, item.IsActive),
                    nameof(Category),
                    item.Key);

                context.Categories.Add(existing);
                existingAll.Add(existing);
                return existing;
            },
            nameof(Category),
            ct);
    }

    /// <summary>Seeds courses together with their cover images, category links, and instructor assignments.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Course seed definitions.</param>
    /// <param name="categoriesByKey">Previously resolved catalog categories keyed by symbolic key.</param>
    /// <param name="instructorsByKey">Previously resolved instructor profiles keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic course key to its <see cref="Course"/> entity.</returns>
    private static async Task<Dictionary<string, Course>> SeedCoursesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedCourseModel> items,
        IReadOnlyDictionary<string, Category> categoriesByKey,
        IReadOnlyDictionary<string, InstructorProfile> instructorsByKey,
        CancellationToken ct)
    {
        var slugs = items.Select(c => c.Slug.Trim().ToLowerInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingBySlug = await context.Courses
            .IgnoreQueryFilters()
            .Include(c => c.CourseCategories)
            .Include(c => c.CourseInstructors)
            .Where(c => slugs.Contains(c.Slug))
            .ToDictionaryAsync(c => c.Slug, StringComparer.OrdinalIgnoreCase, ct);

        var map = new Dictionary<string, Course>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var normalizedSlug = item.Slug.Trim().ToLowerInvariant();

            if (!existingBySlug.TryGetValue(normalizedSlug, out var course))
            {
                course = EnsureCreated(
                    Course.Create(
                        item.Name,
                        item.LatinName,
                        item.ShortDescription,
                        item.Description,
                        normalizedSlug,
                        item.Price,
                        item.DiscountType,
                        item.DiscountValue,
                        item.IsSaleActive,
                        item.DisplayStatus,
                        item.IsFeatured,
                        item.IsAmazing),
                    nameof(Course),
                    item.Key);

                if (!string.IsNullOrWhiteSpace(item.MainImage))
                    EnsureApplied(course.SetMainImage(item.MainImage), nameof(Course), item.Key);

                course.ReplaceCategories(item.CategoryKeys.Select(k => categoriesByKey[k].Id));
                course.ReplaceInstructors(item.InstructorKeys.Select(k => instructorsByKey[k].Id));

                context.Courses.Add(course);
                existingBySlug[normalizedSlug] = course;
                changed = true;
            }

            map[item.Key] = course;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds course curriculum sections under their owning courses.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Section seed definitions.</param>
    /// <param name="coursesByKey">Previously resolved courses keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic section key to its <see cref="CourseSection"/> entity.</returns>
    private static async Task<Dictionary<string, CourseSection>> SeedCourseSectionsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedCourseSectionModel> items,
        IReadOnlyDictionary<string, Course> coursesByKey,
        CancellationToken ct)
    {
        var courseIds = coursesByKey.Values.Select(c => c.Id).ToHashSet();
        var existingSections = await context.CourseSections
            .IgnoreQueryFilters()
            .Where(s => courseIds.Contains(s.CourseId))
            .ToListAsync(ct);

        var map = new Dictionary<string, CourseSection>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var courseId = coursesByKey[item.CourseKey].Id;
            var trimmedTitle = item.Title.Trim();

            var existing = existingSections.FirstOrDefault(s =>
                s.CourseId == courseId && string.Equals(s.Title, trimmedTitle, StringComparison.Ordinal));

            if (existing is null)
            {
                existing = EnsureCreated(
                    CourseSection.Create(courseId, trimmedTitle, item.DisplayOrder),
                    nameof(CourseSection),
                    item.Key);

                context.CourseSections.Add(existing);
                existingSections.Add(existing);
                changed = true;
            }

            map[item.Key] = existing;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds curriculum episodes configured with external Aparat video URLs and durations.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Episode seed definitions.</param>
    /// <param name="sectionsByKey">Previously resolved course sections keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic episode key to its <see cref="Episode"/> entity.</returns>
    private static async Task<Dictionary<string, Episode>> SeedEpisodesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedEpisodeModel> items,
        IReadOnlyDictionary<string, CourseSection> sectionsByKey,
        CancellationToken ct)
    {
        var sectionIds = sectionsByKey.Values.Select(s => s.Id).ToHashSet();
        var existingEpisodes = await context.Episodes
            .IgnoreQueryFilters()
            .Where(e => sectionIds.Contains(e.SectionId))
            .ToListAsync(ct);

        var map = new Dictionary<string, Episode>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var sectionId = sectionsByKey[item.SectionKey].Id;
            var trimmedTitle = item.Title.Trim();

            var existing = existingEpisodes.FirstOrDefault(e =>
                e.SectionId == sectionId && string.Equals(e.Title, trimmedTitle, StringComparison.Ordinal));

            if (existing is null)
            {
                existing = EnsureCreated(
                    Episode.Create(sectionId, trimmedTitle, item.Description, item.DisplayOrder, item.IsFree),
                    nameof(Episode),
                    item.Key);

                TimeSpan? duration = item.DurationSeconds > 0 ? TimeSpan.FromSeconds(item.DurationSeconds) : null;
                EnsureApplied(existing.SetVideoUrl(item.VideoUrl, duration), nameof(Episode), item.Key);

                context.Episodes.Add(existing);
                existingEpisodes.Add(existing);
                changed = true;
            }

            map[item.Key] = existing;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds downloadable episode attachment metadata records.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Attachment seed definitions.</param>
    /// <param name="episodesByKey">Previously resolved episodes keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedEpisodeAttachmentsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedEpisodeAttachmentModel> items,
        IReadOnlyDictionary<string, Episode> episodesByKey,
        CancellationToken ct)
    {
        var episodeIds = episodesByKey.Values.Select(e => e.Id).ToHashSet();
        var existing = await context.EpisodeAttachments
            .IgnoreQueryFilters()
            .Where(a => episodeIds.Contains(a.EpisodeId))
            .ToListAsync(ct);

        var changed = false;

        foreach (var item in items)
        {
            var episodeId = episodesByKey[item.EpisodeKey].Id;

            if (existing.Any(a => a.EpisodeId == episodeId && string.Equals(a.FileName, item.FileName.Trim(), StringComparison.Ordinal)))
                continue;

            var attachment = EnsureCreated(
                EpisodeAttachment.Create(episodeId, item.FileName, item.StoragePath, item.ContentType, item.Size),
                nameof(EpisodeAttachment),
                $"{item.EpisodeKey}:{item.FileName}");

            context.EpisodeAttachments.Add(attachment);
            existing.Add(attachment);
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>Seeds course-specific frequently asked questions.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Course FAQ seed definitions.</param>
    /// <param name="coursesByKey">Previously resolved courses keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedCourseFaqsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedCourseFaqModel> items,
        IReadOnlyDictionary<string, Course> coursesByKey,
        CancellationToken ct)
    {
        var courseIds = coursesByKey.Values.Select(c => c.Id).ToHashSet();
        var existing = await context.CourseFaqs
            .IgnoreQueryFilters()
            .Where(f => courseIds.Contains(f.CourseId))
            .ToListAsync(ct);

        var changed = false;

        foreach (var item in items)
        {
            var courseId = coursesByKey[item.CourseKey].Id;
            var trimmedTitle = item.Title.Trim();

            if (existing.Any(f => f.CourseId == courseId && string.Equals(f.Title, trimmedTitle, StringComparison.Ordinal)))
                continue;

            var faq = EnsureCreated(
                CourseFaq.Create(courseId, trimmedTitle, item.Description, item.DisplayOrder, item.IsActive),
                nameof(CourseFaq),
                $"{item.CourseKey}:{item.DisplayOrder}");

            context.CourseFaqs.Add(faq);
            existing.Add(faq);
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>Seeds blog categories iteratively by hierarchy level so parent identifiers exist before children.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Blog category seed definitions.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic blog category key to its <see cref="BlogCategory"/> entity.</returns>
    private static async Task<Dictionary<string, BlogCategory>> SeedBlogCategoriesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedBlogCategoryModel> items,
        CancellationToken ct)
    {
        var existingBySlug = await context.BlogCategories
            .IgnoreQueryFilters()
            .ToDictionaryAsync(bc => bc.Slug, StringComparer.OrdinalIgnoreCase, ct);

        return await SeedHierarchyAsync<SeedBlogCategoryModel, BlogCategory>(
            context,
            items,
            item => item.Key,
            item => item.ParentKey,
            (item, parent) =>
            {
                var normalizedSlug = item.Slug.Trim().ToLowerInvariant();
                if (existingBySlug.TryGetValue(normalizedSlug, out var category))
                    return category;

                var parentId = parent?.Id;
                category = EnsureCreated(
                    BlogCategory.Create(item.Name, item.LatinName, normalizedSlug, item.DisplayOrder, parentId, item.IsActive),
                    nameof(BlogCategory),
                    item.Key);

                context.BlogCategories.Add(category);
                existingBySlug[normalizedSlug] = category;
                return category;
            },
            nameof(BlogCategory),
            ct);
    }

    /// <summary>Seeds blog posts with cover images and category/author associations.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Blog post seed definitions.</param>
    /// <param name="usersByKey">Previously resolved authors keyed by symbolic key.</param>
    /// <param name="categoriesByKey">Previously resolved blog categories keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic post key to its <see cref="BlogPost"/> entity.</returns>
    private static async Task<Dictionary<string, BlogPost>> SeedBlogPostsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedBlogPostModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        IReadOnlyDictionary<string, BlogCategory> categoriesByKey,
        CancellationToken ct)
    {
        var slugs = items.Select(p => p.Slug.Trim().ToLowerInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingBySlug = await context.BlogPosts
            .IgnoreQueryFilters()
            .Where(p => slugs.Contains(p.Slug))
            .ToDictionaryAsync(p => p.Slug, StringComparer.OrdinalIgnoreCase, ct);

        var map = new Dictionary<string, BlogPost>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var normalizedSlug = item.Slug.Trim().ToLowerInvariant();

            if (!existingBySlug.TryGetValue(normalizedSlug, out var post))
            {
                post = EnsureCreated(
                    BlogPost.Create(
                        item.Title,
                        item.ShortDescription,
                        item.Content,
                        usersByKey[item.AuthorKey].Id,
                        categoriesByKey[item.CategoryKey].Id,
                        normalizedSlug,
                        item.DisplayOrder,
                        item.DisplayStatus),
                    nameof(BlogPost),
                    item.Key);

                if (!string.IsNullOrWhiteSpace(item.Image))
                    EnsureApplied(post.SetImage(item.Image), nameof(BlogPost), item.Key);

                context.BlogPosts.Add(post);
                existingBySlug[normalizedSlug] = post;
                changed = true;
            }

            map[item.Key] = post;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds global platform FAQs shown on public pages.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">FAQ seed definitions.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedFaqsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedFaqModel> items,
        CancellationToken ct)
    {
        var existingTitles = await context.Faqs
            .IgnoreQueryFilters()
            .Select(f => f.Title)
            .ToHashSetAsync(StringComparer.Ordinal, ct);

        var changed = false;

        foreach (var item in items)
        {
            var trimmedTitle = item.Title.Trim();
            if (existingTitles.Contains(trimmedTitle))
                continue;

            var faq = EnsureCreated(
                Faq.Create(trimmedTitle, item.Description, item.DisplayOrder, item.IsActive),
                nameof(Faq),
                trimmedTitle);

            context.Faqs.Add(faq);
            existingTitles.Add(trimmedTitle);
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>Seeds promotional discount coupons with normalized uppercase codes.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Coupon seed definitions.</param>
    /// <param name="utcNow">Current UTC timestamp used as baseline for relative validity dates.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic coupon key to its <see cref="Coupon"/> entity.</returns>
    private static async Task<Dictionary<string, Coupon>> SeedCouponsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedCouponModel> items,
        DateTime utcNow,
        CancellationToken ct)
    {
        var normalizedCodes = items.Select(c => Coupon.NormalizeCode(c.Code)).ToHashSet(StringComparer.Ordinal);
        var existingByCode = await context.Coupons
            .IgnoreQueryFilters()
            .Where(c => normalizedCodes.Contains(c.Code))
            .ToDictionaryAsync(c => c.Code, StringComparer.Ordinal, ct);

        var map = new Dictionary<string, Coupon>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var normalizedCode = Coupon.NormalizeCode(item.Code);

            if (!existingByCode.TryGetValue(normalizedCode, out var coupon))
            {
                coupon = EnsureCreated(
                    Coupon.Create(
                        normalizedCode,
                        item.Type,
                        item.Value,
                        item.MinOrderAmount,
                        item.UsageLimit,
                        utcNow.AddDays(item.StartOffsetDays),
                        utcNow.AddDays(item.EndOffsetDays),
                        item.IsActive),
                    nameof(Coupon),
                    item.Key);

                context.Coupons.Add(coupon);
                existingByCode[normalizedCode] = coupon;
                changed = true;
            }

            map[item.Key] = coupon;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds customer orders and their <see cref="OrderItem"/> lines, settling paid orders cleanly.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Order seed definitions.</param>
    /// <param name="usersByKey">Previously resolved users keyed by symbolic key.</param>
    /// <param name="coursesByKey">Previously resolved courses keyed by symbolic key.</param>
    /// <param name="couponsByKey">Previously resolved coupons keyed by symbolic key.</param>
    /// <param name="utcNow">Current UTC baseline for historical order timestamps.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic order key to its <see cref="Order"/> entity.</returns>
    private static async Task<Dictionary<string, Order>> SeedOrdersAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedOrderModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        IReadOnlyDictionary<string, Course> coursesByKey,
        IReadOnlyDictionary<string, Coupon> couponsByKey,
        DateTime utcNow,
        CancellationToken ct)
    {
        var userIds = usersByKey.Values.Select(u => u.Id).ToHashSet();
        var existingOrders = await context.Orders
            .IgnoreQueryFilters()
            .Include(o => o.OrderItems)
            .Where(o => userIds.Contains(o.UserId))
            .ToListAsync(ct);

        var map = new Dictionary<string, Order>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var userId = usersByKey[item.UserKey].Id;
            var firstCourseId = coursesByKey[item.Items[0].CourseKey].Id;

            var existing = existingOrders.FirstOrDefault(o =>
                o.UserId == userId
                && o.OrderItems.Any(oi => oi.CourseId == firstCourseId));

            if (existing is null)
            {
                Coupon? coupon = null;
                CouponId? couponId = null;

                if (!string.IsNullOrWhiteSpace(item.CouponKey) && couponsByKey.TryGetValue(item.CouponKey, out coupon))
                    couponId = coupon.Id;

                var createdAt = utcNow.AddDays(-Math.Max(1, item.CreatedDaysAgo));
                var expiresAt = createdAt.AddMinutes(30);
                var lines = item.Items
                    .Select(line => new OrderLine(coursesByKey[line.CourseKey].Id, line.UnitPrice, line.Quantity))
                    .ToList();

                existing = EnsureCreated(
                    Order.Create(userId, lines, couponId, item.CouponDiscountAmount, createdAt, expiresAt),
                    nameof(Order),
                    item.Key);

                if (coupon is not null)
                    coupon.Reserve();

                switch (item.Status)
                {
                    case OrderStatus.Paid:
                        EnsureApplied(existing.MarkPaid(createdAt.AddMinutes(2)), nameof(Order), item.Key);
                        break;
                    case OrderStatus.Failed:
                        EnsureApplied(existing.MarkFailed(), nameof(Order), item.Key);
                        break;
                    case OrderStatus.Cancelled:
                        EnsureApplied(existing.Cancel(), nameof(Order), item.Key);
                        break;
                }

                context.Orders.Add(existing);
                existingOrders.Add(existing);
                changed = true;
            }

            map[item.Key] = existing;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds gateway payment attempts linked to their corresponding orders.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Payment seed definitions.</param>
    /// <param name="ordersByKey">Previously resolved orders keyed by symbolic key.</param>
    /// <param name="utcNow">Current UTC baseline for settlement timestamps.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping each JSON symbolic payment key to its <see cref="Payment"/> entity.</returns>
    private static async Task<Dictionary<string, Payment>> SeedPaymentsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedPaymentModel> items,
        IReadOnlyDictionary<string, Order> ordersByKey,
        DateTime utcNow,
        CancellationToken ct)
    {
        var authorities = items.Select(p => p.Authority.Trim()).ToHashSet(StringComparer.Ordinal);
        var existingByAuthority = await context.Payments
            .IgnoreQueryFilters()
            .Where(p => p.Authority != null && authorities.Contains(p.Authority))
            .ToDictionaryAsync(p => p.Authority!, StringComparer.Ordinal, ct);

        var map = new Dictionary<string, Payment>(StringComparer.Ordinal);
        var changed = false;

        foreach (var item in items)
        {
            var authority = item.Authority.Trim();

            if (!existingByAuthority.TryGetValue(authority, out var payment))
            {
                var orderId = ordersByKey[item.OrderKey].Id;
                payment = EnsureCreated(
                    Payment.Create(orderId, item.PaymentMethod, item.Amount),
                    nameof(Payment),
                    item.Key);

                EnsureApplied(payment.AttachAuthority(authority), nameof(Payment), item.Key);

                if (item.Status == PaymentStatus.Successful && !string.IsNullOrWhiteSpace(item.TrackingNumber))
                {
                    var paidAt = utcNow.AddDays(-Math.Max(1, item.PaidDaysAgo)).AddMinutes(2);
                    EnsureApplied(payment.MarkSuccessful(item.TrackingNumber, paidAt), nameof(Payment), item.Key);
                }
                else if (item.Status == PaymentStatus.Failed)
                {
                    EnsureApplied(payment.MarkFailed(), nameof(Payment), item.Key);
                }
                else if (item.Status == PaymentStatus.Cancelled)
                {
                    EnsureApplied(payment.Cancel(), nameof(Payment), item.Key);
                }

                context.Payments.Add(payment);
                existingByAuthority[authority] = payment;
                changed = true;
            }

            map[item.Key] = payment;
        }

        if (changed)
            await context.SaveChangesAsync(ct);

        return map;
    }

    /// <summary>Seeds immutable purchase invoices and their line snapshots for paid orders.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Invoice seed definitions.</param>
    /// <param name="ordersByKey">Previously resolved orders keyed by symbolic key.</param>
    /// <param name="paymentsByKey">Previously resolved payments keyed by symbolic key.</param>
    /// <param name="usersByKey">Previously resolved users keyed by symbolic key.</param>
    /// <param name="coursesByKey">Previously resolved courses keyed by symbolic key.</param>
    /// <param name="utcNow">Current UTC baseline for invoice issue timestamps.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedInvoicesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedInvoiceModel> items,
        IReadOnlyDictionary<string, Order> ordersByKey,
        IReadOnlyDictionary<string, Payment> paymentsByKey,
        IReadOnlyDictionary<string, User> usersByKey,
        IReadOnlyDictionary<string, Course> coursesByKey,
        DateTime utcNow,
        CancellationToken ct)
    {
        var numbers = items.Select(i => i.InvoiceNumber.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingNumbers = await context.Invoices
            .IgnoreQueryFilters()
            .Where(i => numbers.Contains(i.InvoiceNumber))
            .Select(i => i.InvoiceNumber)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct);

        var changed = false;

        foreach (var item in items)
        {
            var number = item.InvoiceNumber.Trim();
            if (existingNumbers.Contains(number))
                continue;

            var issuedAt = utcNow.AddDays(-Math.Max(1, item.IssuedDaysAgo)).AddMinutes(2);
            var lines = item.Items
                .Select(line => new InvoiceLine(
                    coursesByKey[line.CourseKey].Id,
                    line.ProductName,
                    line.Quantity,
                    line.UnitPrice,
                    line.Discount))
                .ToList();

            var invoice = EnsureCreated(
                Invoice.Issue(
                    ordersByKey[item.OrderKey].Id,
                    paymentsByKey[item.PaymentKey].Id,
                    usersByKey[item.UserKey].Id,
                    number,
                    item.CustomerName,
                    item.CustomerPhone,
                    item.CustomerEmail,
                    lines,
                    item.CouponCode,
                    item.CouponDiscount,
                    item.Tax,
                    issuedAt),
                nameof(Invoice),
                number);

            context.Invoices.Add(invoice);
            existingNumbers.Add(number);
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>Seeds user course ownership grants corresponding to settled orders.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Enrollment seed definitions.</param>
    /// <param name="usersByKey">Previously resolved users keyed by symbolic key.</param>
    /// <param name="coursesByKey">Previously resolved courses keyed by symbolic key.</param>
    /// <param name="ordersByKey">Previously resolved orders keyed by symbolic key.</param>
    /// <param name="utcNow">Current UTC baseline for purchase timestamps.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedUserCoursesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedUserCourseModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        IReadOnlyDictionary<string, Course> coursesByKey,
        IReadOnlyDictionary<string, Order> ordersByKey,
        DateTime utcNow,
        CancellationToken ct)
    {
        var userIds = usersByKey.Values.Select(u => u.Id).ToHashSet();
        var existingPairs = (await context.UserCourses
                .Where(uc => userIds.Contains(uc.UserId))
                .Select(uc => new { uc.UserId, uc.CourseId })
                .ToListAsync(ct))
            .Select(x => (x.UserId, x.CourseId))
            .ToHashSet();

        var changed = false;

        foreach (var item in items)
        {
            var userId = usersByKey[item.UserKey].Id;
            var courseId = coursesByKey[item.CourseKey].Id;

            if (!existingPairs.Add((userId, courseId)))
                continue;

            var purchasedAt = utcNow.AddDays(-Math.Max(1, item.PurchasedDaysAgo)).AddMinutes(2);
            var enrollment = UserCourse.Grant(userId, courseId, ordersByKey[item.OrderKey].Id, purchasedAt);
            context.UserCourses.Add(enrollment);
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>Seeds per-episode playback progress records for students.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Watch progress seed definitions.</param>
    /// <param name="usersByKey">Previously resolved users keyed by symbolic key.</param>
    /// <param name="episodesByKey">Previously resolved episodes keyed by symbolic key.</param>
    /// <param name="utcNow">Current UTC baseline for viewing timestamps.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedUserEpisodeProgressesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedUserEpisodeProgressModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        IReadOnlyDictionary<string, Episode> episodesByKey,
        DateTime utcNow,
        CancellationToken ct)
    {
        var userIds = usersByKey.Values.Select(u => u.Id).ToHashSet();
        var existingPairs = (await context.UserEpisodeProgresses
                .Where(p => userIds.Contains(p.UserId))
                .Select(p => new { p.UserId, p.EpisodeId })
                .ToListAsync(ct))
            .Select(x => (x.UserId, x.EpisodeId))
            .ToHashSet();

        var changed = false;

        foreach (var item in items)
        {
            var userId = usersByKey[item.UserKey].Id;
            var episodeId = episodesByKey[item.EpisodeKey].Id;

            if (!existingPairs.Add((userId, episodeId)))
                continue;

            var startedAt = utcNow.AddDays(-Math.Max(1, item.WatchedDaysAgo));
            var progress = UserEpisodeProgress.Start(userId, episodeId, startedAt);
            var position = item.PositionSeconds > 0 ? TimeSpan.FromSeconds(item.PositionSeconds) : (TimeSpan?)null;

            if (item.IsCompleted)
                progress.Complete(position, startedAt.AddMinutes(5));
            else
                progress.Touch(position, startedAt.AddMinutes(3));

            context.UserEpisodeProgresses.Add(progress);
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>Seeds wishlist / favorite course links for sample users.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Favorite course seed definitions.</param>
    /// <param name="usersByKey">Previously resolved users keyed by symbolic key.</param>
    /// <param name="coursesByKey">Previously resolved courses keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedFavoriteCoursesAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedFavoriteCourseModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        IReadOnlyDictionary<string, Course> coursesByKey,
        CancellationToken ct)
    {
        var userIds = usersByKey.Values.Select(u => u.Id).ToHashSet();
        var existingPairs = (await context.FavoriteCourses
                .Where(f => userIds.Contains(f.UserId))
                .Select(f => new { f.UserId, f.CourseId })
                .ToListAsync(ct))
            .Select(x => (x.UserId, x.CourseId))
            .ToHashSet();

        var changed = false;

        foreach (var item in items)
        {
            var userId = usersByKey[item.UserKey].Id;
            var courseId = coursesByKey[item.CourseKey].Id;

            if (!existingPairs.Add((userId, courseId)))
                continue;

            context.FavoriteCourses.Add(FavoriteCourse.Create(userId, courseId));
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>Seeds course and blog post comments iteratively so parent identifiers exist before replies.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Comment seed definitions.</param>
    /// <param name="usersByKey">Previously resolved authors keyed by symbolic key.</param>
    /// <param name="coursesByKey">Previously resolved courses keyed by symbolic key.</param>
    /// <param name="blogPostsByKey">Previously resolved blog posts keyed by symbolic key.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task SeedCommentsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedCommentModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        IReadOnlyDictionary<string, Course> coursesByKey,
        IReadOnlyDictionary<string, BlogPost> blogPostsByKey,
        CancellationToken ct)
    {
        var existingComments = await context.Comments
            .IgnoreQueryFilters()
            .ToListAsync(ct);

        await SeedHierarchyAsync<SeedCommentModel, Comment>(
            context,
            items,
            item => item.Key,
            item => item.ParentKey,
            (item, parent) =>
            {
                var authorId = usersByKey[item.AuthorKey].Id;
                var courseId = !string.IsNullOrWhiteSpace(item.CourseKey) ? coursesByKey[item.CourseKey].Id : (CourseId?)null;
                var blogPostId = !string.IsNullOrWhiteSpace(item.BlogPostKey) ? blogPostsByKey[item.BlogPostKey].Id : (BlogPostId?)null;
                var parentId = parent?.Id;
                var trimmedBody = item.Body.Trim();

                var existing = existingComments.FirstOrDefault(c =>
                    c.AuthorId == authorId
                    && c.CourseId == courseId
                    && c.BlogPostId == blogPostId
                    && c.ParentId == parentId
                    && string.Equals(c.Body, trimmedBody, StringComparison.Ordinal));

                if (existing is not null)
                    return existing;

                existing = EnsureCreated(
                    Comment.Create(trimmedBody, courseId, blogPostId, authorId, parentId),
                    nameof(Comment),
                    item.Key);

                context.Comments.Add(existing);
                existingComments.Add(existing);
                return existing;
            },
            nameof(Comment),
            ct);
    }

    /// <summary>Seeds support tickets with their conversation threads. Departments and topics are owned by the infrastructure seeder, so each ticket names the ones it belongs to and is placed by that name.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="items">Ticket seed definitions.</param>
    /// <param name="usersByKey">Previously resolved users keyed by symbolic key; they author the customer and staff replies.</param>
    /// <param name="utcNow">Current UTC baseline for ticket timestamps.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    private static async Task SeedTicketsAsync(
        WhylandDbContext context,
        IReadOnlyList<SeedTicketModel> items,
        IReadOnlyDictionary<string, User> usersByKey,
        DateTime utcNow,
        CancellationToken ct)
    {
        if (items.Count == 0)
            return;

        var departments = await context.TicketDepartments
            .ToDictionaryAsync(d => d.Name, StringComparer.Ordinal, ct);
        var topics = await context.TicketTopics.ToListAsync(ct);

        var subjects = items.Select(t => t.Subject.Trim()).ToHashSet(StringComparer.Ordinal);
        var existing = await context.Tickets
            .Where(t => subjects.Contains(t.Subject))
            .Select(t => new { t.UserId, t.Subject })
            .ToListAsync(ct);
        var existingPairs = existing
            .Select(x => (x.UserId, x.Subject))
            .ToHashSet();

        var changed = false;

        foreach (var item in items)
        {
            var subject = item.Subject.Trim();
            var userId = usersByKey[item.UserKey].Id;

            if (!existingPairs.Add((userId, subject)))
                continue;

            if (!departments.TryGetValue(item.DepartmentTitle.Trim(), out var department))
                throw new InvalidOperationException(
                    $"Seeded Ticket '{item.Key}' names the unknown support department '{item.DepartmentTitle}'.");

            var topic = topics.FirstOrDefault(t =>
                t.DepartmentId == department.Id
                && string.Equals(t.Title, item.TopicTitle.Trim(), StringComparison.Ordinal));

            if (topic is null)
                throw new InvalidOperationException(
                    $"Seeded Ticket '{item.Key}' names the unknown topic '{item.TopicTitle}'.");

            var createdAt = utcNow.AddDays(-Math.Max(1, item.CreatedDaysAgo));
            var openingBody = item.Messages.Count > 0 ? item.Messages[0].Body : subject;

            var ticket = EnsureCreated(
                Ticket.Create(
                    userId,
                    department.Id,
                    topic.Id,
                    item.Priority ?? topic.Priority,
                    subject,
                    openingBody,
                    null,
                    createdAt),
                nameof(Ticket),
                item.Key);

            var at = createdAt;

            foreach (var message in item.Messages.Skip(1))
            {
                at = at.AddHours(Math.Max(1, message.HoursAfterPrevious));

                var authorKey = string.IsNullOrWhiteSpace(message.AuthorKey) ? item.UserKey : message.AuthorKey;
                var authorId = usersByKey[authorKey].Id;

                if (message.IsStaff)
                    EnsureCreated(ticket.AddStaffReply(authorId, message.Body, null, at), nameof(Ticket), item.Key);
                else
                    EnsureCreated(
                        ticket.AddCustomerReply(userId, message.Body, null, at, TimeSpan.FromDays(7)),
                        nameof(Ticket),
                        item.Key);
            }

            if (item.Status == TicketStatus.Closed)
                EnsureApplied(ticket.Close(userId, at), nameof(Ticket), item.Key);

            context.Tickets.Add(ticket);
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    #endregion

    #region Helpers

    /// <summary>Resolves the physical path to the configured sample data JSON file across output and content roots.</summary>
    /// <param name="configuredPath">Configured absolute or relative JSON path.</param>
    /// <param name="environment">Host environment providing the web content root.</param>
    /// <returns>The full path to the first matching file, or <see langword="null"/> when absent.</returns>
    private static string? ResolveJsonFilePath(string configuredPath, IHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
            return null;

        var normalized = configuredPath.Trim().Replace('/', Path.DirectorySeparatorChar);

        if (Path.IsPathRooted(normalized))
            return File.Exists(normalized) ? Path.GetFullPath(normalized) : null;

        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, normalized),
            Path.Combine(environment.ContentRootPath, normalized),
            Path.Combine(environment.ContentRootPath, "..", "Whyland.Infrastructure", normalized),
        };

        return candidates
            .Select(Path.GetFullPath)
            .FirstOrDefault(File.Exists);
    }

    /// <summary>Reads and deserializes the JSON seed dataset asynchronously from disk.</summary>
    /// <param name="jsonPath">Full file path to the UTF-8 JSON file.</param>
    /// <param name="ct">A token to cancel the read operation.</param>
    /// <returns>The parsed <see cref="SampleSeedDataModel"/> instance, or <see langword="null"/>.</returns>
    private static async Task<SampleSeedDataModel?> LoadSeedDataAsync(string jsonPath, CancellationToken ct)
    {
        await using var stream = File.OpenRead(jsonPath);
        return await JsonSerializer.DeserializeAsync<SampleSeedDataModel>(stream, SerializerOptions, ct);
    }

    /// <summary>Seeds a self-referencing parent-child hierarchy one depth wave at a time, persisting each wave via <see cref="DbContext.SaveChangesAsync(CancellationToken)"/> so database-generated identifiers are assigned before any child reads its parent identifier.</summary>
    /// <typeparam name="TItem">The JSON seed item model type.</typeparam>
    /// <typeparam name="TEntity">The domain entity type.</typeparam>
    /// <param name="context">The database context.</param>
    /// <param name="items">Seed items arranged across arbitrary hierarchy depths.</param>
    /// <param name="getKey">Extracts the unique symbolic JSON key of an item.</param>
    /// <param name="getParentKey">Extracts the optional symbolic parent key of an item.</param>
    /// <param name="resolveOrCreate">
    /// Callback invoked with the seed item and its already-saved parent entity (or <see langword="null"/>
    /// for root items) to return an existing or newly created entity.
    /// </param>
    /// <param name="entityTypeName">Friendly entity type name used in diagnostic messages.</param>
    /// <param name="ct">A token to cancel the operation.</param>
    /// <returns>A dictionary mapping every JSON symbolic key to its saved entity.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when a parent key cycle or missing parent prevents remaining nodes from resolving.
    /// </exception>
    private static async Task<Dictionary<string, TEntity>> SeedHierarchyAsync<TItem, TEntity>(
        WhylandDbContext context,
        IReadOnlyList<TItem> items,
        Func<TItem, string> getKey,
        Func<TItem, string?> getParentKey,
        Func<TItem, TEntity?, TEntity> resolveOrCreate,
        string entityTypeName,
        CancellationToken ct)
        where TEntity : class
    {
        var savedMap = new Dictionary<string, TEntity>(StringComparer.Ordinal);
        var remaining = new List<TItem>(items);

        while (remaining.Count > 0)
        {
            var waveMap = new Dictionary<string, TEntity>(StringComparer.Ordinal);
            var nextRemaining = new List<TItem>();

            foreach (var item in remaining)
            {
                var parentKey = getParentKey(item);
                TEntity? parent = default;

                // Only resolve parents already committed in an earlier SaveChangesAsync wave so
                // database-generated strongly-typed identity keys are non-zero.
                if (parentKey is not null && !savedMap.TryGetValue(parentKey, out parent))
                {
                    nextRemaining.Add(item);
                    continue;
                }

                waveMap[getKey(item)] = resolveOrCreate(item, parent);
            }

            if (waveMap.Count == 0)
                throw new InvalidOperationException(
                    $"Unresolvable or cyclic ParentKey hierarchy detected in seeded {entityTypeName}.");

            await context.SaveChangesAsync(ct);

            foreach (var pair in waveMap)
                savedMap[pair.Key] = pair.Value;

            remaining = nextRemaining;
        }

        return savedMap;
    }

    /// <summary>Unwraps a successful entity creation result or throws an explicit configuration/seed diagnostic error.</summary>
    /// <typeparam name="TEntity">Aggregate or entity type being created.</typeparam>
    /// <param name="result">Domain factory execution result.</param>
    /// <param name="entityName">Friendly entity type name for error diagnostics.</param>
    /// <param name="key">Symbolic record identifier from the JSON document.</param>
    /// <returns>The validated entity instance on success.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a domain invariant refuses the seed record.</exception>
    private static TEntity EnsureCreated<TEntity>(Result<TEntity> result, string entityName, string key)
    {
        if (result.IsFailure)
            throw new InvalidOperationException(
                $"Seeded {entityName} '{key}' violated a domain invariant: {result.Error}");

        return result.Data!;
    }

    /// <summary>Asserts that a domain mutation succeeded on a seeded entity.</summary>
    /// <param name="result">Domain mutation execution result.</param>
    /// <param name="entityName">Friendly entity type name for error diagnostics.</param>
    /// <param name="key">Symbolic record identifier from the JSON document.</param>
    /// <exception cref="InvalidOperationException">Thrown when a domain invariant refuses the transition.</exception>
    private static void EnsureApplied(Result result, string entityName, string key)
    {
        if (result.IsFailure)
            throw new InvalidOperationException(
                $"Seeded {entityName} '{key}' failed transition: {result.Error}");
    }

    #endregion
}

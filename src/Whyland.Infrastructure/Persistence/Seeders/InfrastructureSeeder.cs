using Whyland.Application.Common.Authorization;
using Whyland.Application.Common.Options;
using Whyland.Application.Common.Validation;
using Whyland.Infrastructure.Services;
using Whyland.Shared.Constants;
using Whyland.Shared.Dtos.Settings;

namespace Whyland.Infrastructure.Persistence.Seeders;

/// <summary>Seeds initial system data required for first operation: system roles, system permissions, permission-role assignments and a super admin user.</summary>
public static class InfrastructureSeeder
{
    #region Fields
    private const string SuperAdminRoleName = RoleNames.SuperAdmin;
    private const string AdminRoleName = RoleNames.Admin;
    private const string InstructorRoleName = RoleNames.Instructor;
    #endregion

    #region Helpers
    /// <summary>The permissions each seeded staff role holds.</summary>
    private static readonly Dictionary<string, string[]> RolePermissionBaseline = new(StringComparer.Ordinal)
    {
        // Runs the panel end to end, except the two modules that hand out authority: a manager who
        // could grant themselves the keys above them would leave no seat that outranks them.
        [AdminRoleName] =
        [
            Permissions.Dashboard.View,
            Permissions.Courses.View, Permissions.Courses.Create, Permissions.Courses.Edit, Permissions.Courses.Delete,
            Permissions.Categories.View, Permissions.Categories.Create, Permissions.Categories.Edit, Permissions.Categories.Delete,
            Permissions.Users.View, Permissions.Users.Create, Permissions.Users.Edit, Permissions.Users.Delete,
            Permissions.Orders.View,
            Permissions.Payments.View,
            Permissions.Invoices.View,
            Permissions.Coupons.View, Permissions.Coupons.Create, Permissions.Coupons.Edit, Permissions.Coupons.Delete,
            Permissions.Blogs.View, Permissions.Blogs.Create, Permissions.Blogs.Edit, Permissions.Blogs.Delete,
            Permissions.BlogCategories.View, Permissions.BlogCategories.Create, Permissions.BlogCategories.Edit, Permissions.BlogCategories.Delete,
            Permissions.Faqs.View, Permissions.Faqs.Create, Permissions.Faqs.Edit, Permissions.Faqs.Delete,
            Permissions.Comments.View, Permissions.Comments.Delete,
            Permissions.Settings.View, Permissions.Settings.Edit,
            Permissions.Tickets.View, Permissions.Tickets.Reply, Permissions.Tickets.Delete, Permissions.Tickets.DepartmentManage,
        ],

        // Teaches: writes courses and reads the catalogue a course hangs on. Deleting a published
        // course, touching another person's account, or the site's own content and settings is not
        // part of the job, so those keys stay with Admin and SuperAdmin.
        [InstructorRoleName] =
        [
            Permissions.Dashboard.View,
            Permissions.Courses.View, Permissions.Courses.Create, Permissions.Courses.Edit,
            Permissions.Categories.View,
        ],
    };

    /// <summary>Seeds the database with default roles, permissions, and a super admin user.</summary>
    /// <param name="context">The database context.</param>
    /// <param name="admin">The account the seeder creates or keeps, read from configuration.</param>
    /// <param name="logger">Reports the cases where the configured admin cannot be used.</param>
    public static async Task SeedDatabaseAsync(
        this WhylandDbContext context,
        AdminAccountOptions admin,
        ILogger logger)
    {
        await SeedRolesAsync(context);
        await SeedPermissionsAsync(context);
        await SeedSuperAdminAsync(context, admin, logger);
        await SeedRolePermissionsAsync(context);
        await BackfillDefaultRoleAsync(context);
        await SeedSiteSettingsAsync(context);
        await SeedSupportCatalogAsync(context);
    }

    /// <summary>Gives the ordinary-user role to every live account that does not hold it.</summary>
    /// <param name="context">The database context to work through.</param>
    private static async Task BackfillDefaultRoleAsync(WhylandDbContext context)
    {
        var defaultRole = await context.Roles.FirstOrDefaultAsync(x => x.Name == RoleNames.User);
        if (defaultRole is null)
            return;

        var missing = await context.Users
            .Where(u => !context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == defaultRole.Id))
            .Select(u => u.Id)
            .ToListAsync();

        if (missing.Count == 0)
            return;

        foreach (var userId in missing)
        {
            await context.UserRoles.AddAsync(UserRole.Create(userId, defaultRole.Id));
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Seeds the default system roles if none exist.</summary>
    /// <param name="context">The database context to work through.</param>
    private static async Task SeedRolesAsync(WhylandDbContext context)
    {
        if (await context.Roles.IgnoreQueryFilters().AnyAsync())
            return;

        var roles = new List<Role>
        {
            Created(Role.Create(SuperAdminRoleName, "مدیر ارشد", true)),
            Created(Role.Create(AdminRoleName, "مدیر", true)),
            Created(Role.Create(InstructorRoleName, "مدرس", true)),
            Created(Role.Create(RoleNames.User, "کاربر عادی", true)),
        };

        await context.Roles.AddRangeAsync(roles);
        await context.SaveChangesAsync();
    }

    /// <summary>Seeds the system permissions, keyed on the permission key so keys added later reach existing databases.</summary>
    /// <param name="context">The database context to work through.</param>
    private static async Task SeedPermissionsAsync(WhylandDbContext context)
    {
        var wanted = GetPermissionsList();

        var existingKeys = await context.Permissions.IgnoreQueryFilters()
            .Select(x => x.Key)
            .ToListAsync();

        var missing = wanted.Where(x => !existingKeys.Contains(x.Key)).ToList();

        if (missing.Count == 0)
            return;

        await context.Permissions.AddRangeAsync(missing);
        await context.SaveChangesAsync();
    }

    /// <summary>Creates or keeps the super admin account.</summary>
    /// <param name="context">The database context to work through.</param>
    /// <param name="admin">The admin.</param>
    /// <param name="logger">The logger.</param>
    private static async Task SeedSuperAdminAsync(
        WhylandDbContext context,
        AdminAccountOptions admin,
        ILogger logger)
    {
        var superAdminRole = await context.Roles.FirstOrDefaultAsync(x =>
            x.Name == SuperAdminRoleName
        );

        if (superAdminRole is null)
            return;

        // Normalized exactly like the login flow normalizes what the admin types, or the two values
        // would never match.
        var phoneNumber = string.IsNullOrWhiteSpace(admin.PhoneNumber)
            ? null
            : PhoneNormalizer.Normalize(admin.PhoneNumber);

        var adminUserId = await context.UserRoles
            .Where(x => x.RoleId == superAdminRole.Id)
            .Select(x => x.UserId)
            .FirstOrDefaultAsync();

        var user = adminUserId == default
            ? null
            : await context.Users.FirstOrDefaultAsync(x => x.Id == adminUserId);

        if (user is null)
        {
            if (phoneNumber is null)
            {
                logger.LogWarning(
                    "Admin:PhoneNumber is not configured, so no super admin was created. Password " +
                    "sign-in needs a phone number; see Documentation/Whyland-Auth-Setup.md.");
                return;
            }

            if (await context.Users.AnyAsync(x => x.PhoneNumber == phoneNumber))
            {
                logger.LogWarning(
                    "Admin:PhoneNumber {PhoneNumber} already belongs to another account, so no super " +
                    "admin was created.", phoneNumber);
                return;
            }

            var created = User.Create(
                admin.FirstName,
                admin.LastName,
                phoneNumber: phoneNumber,
                email: string.IsNullOrWhiteSpace(admin.Email) ? null : admin.Email.Trim());

            // Both names come from settings, so a pair the account rules refuse is a configuration
            // mistake to report — not a row to force into the table.
            if (created.IsFailure)
            {
                logger.LogWarning(
                    "Admin:FirstName/LastName were refused by the account rules ({Code}), so no super " +
                    "admin was created.", created.Error?.Code);
                return;
            }

            user = created.Data!;

            // A development default, hashed only while the account is being created: an existing
            // password is never overwritten by a restart.
            user.SetPassword(new BCryptPasswordHasher().Hash(admin.Password));

            await context.Users.AddAsync(user);

            // The audit columns are not set here: the interceptor stamps CreatedAt/CreatedBy for
            // every IAuditable entry on save and leaves the update audit empty until a real edit,
            // and UserRole takes its own timestamp on creation.
            await context.UserRoles.AddAsync(
                UserRole.Create(user.Id, superAdminRole.Id)
            );
            await context.SaveChangesAsync();
            return;
        }

        // Ensure the existing super admin holds the super admin role, without re-inserting an
        // assignment that would violate the composite key.
        var hasAssignment = await context.UserRoles.AnyAsync(x =>
            x.UserId == user.Id && x.RoleId == superAdminRole.Id
        );

        if (!hasAssignment)
        {
            await context.UserRoles.AddAsync(
                UserRole.Create(user.Id, superAdminRole.Id)
            );
        }

        if (phoneNumber is not null && user.PhoneNumber != phoneNumber)
        {
            if (await context.Users.AnyAsync(x => x.Id != user.Id && x.PhoneNumber == phoneNumber))
            {
                logger.LogWarning(
                    "Admin:PhoneNumber {PhoneNumber} belongs to another account, so the super admin " +
                    "keeps its current number.", phoneNumber);
            }
            else
            {
                user.BindPhoneNumber(phoneNumber);
                logger.LogInformation("Super admin sign-in number set to {PhoneNumber}.", phoneNumber);
            }
        }

        await context.SaveChangesAsync();
    }

    /// <summary>Grants the seeded roles their permissions (permission-role assignment).</summary>
    /// <param name="context">The database context to work through.</param>
    /// <exception cref="InvalidOperationException">Thrown when the operation is not valid in the current state.</exception>
    private static async Task SeedRolePermissionsAsync(WhylandDbContext context)
    {
        var roles = await context.Roles
            .Where(x => x.Name == SuperAdminRoleName
                     || x.Name == AdminRoleName
                     || x.Name == InstructorRoleName)
            .ToListAsync();

        if (roles.Count == 0)
            return;

        // The baseline is written in key text, not in identifiers: these rows are created by the same
        // run, so their ids are only knowable here, and a re-typed id could not be checked at compile
        // time against what the pages ask for.
        var permissions = await context.Permissions.ToListAsync();
        var idByKey = permissions.ToDictionary(x => x.Key, x => x.Id, StringComparer.Ordinal);

        var existing = (await context.RolePermissions
                .Select(x => new { x.RoleId, x.PermissionId })
                .ToListAsync())
            .Select(x => (x.RoleId, x.PermissionId))
            .ToHashSet();

        var wanted = new List<(RoleId Role, PermissionId Permission)>();

        foreach (var role in roles)
        {
            // The account that can repair the panel holds every key there is.
            if (role.Name == SuperAdminRoleName)
            {
                wanted.AddRange(permissions.Select(x => (role.Id, x.Id)));
                continue;
            }

            if (!RolePermissionBaseline.TryGetValue(role.Name, out var keys))
                continue;

            foreach (var key in keys)
            {
                // A baseline naming a key the permission list does not seed is a mistake in this file,
                // so it stops the startup instead of handing the role a silent nothing.
                if (!idByKey.TryGetValue(key, out var permissionId))
                    throw new InvalidOperationException(
                        $"The {role.Name} baseline grants {key}, which the permission list does not seed.");

                wanted.Add((role.Id, permissionId));
            }
        }

        var missing = wanted.Where(x => !existing.Contains(x)).ToList();

        if (missing.Count == 0)
            return;

        await context.RolePermissions.AddRangeAsync(
            missing.Select(x => RolePermission.Create(x.Role, x.Permission))
        );

        await context.SaveChangesAsync();
    }

    /// <summary>The initial system permission list, which evolves with the admin panel modules.</summary>
    /// <returns>The permissions the seeder inserts.</returns>
    private static List<Permission> GetPermissionsList() =>
        [
            // Course
            Created(Permission.Create("مشاهده دوره‌ها", Permissions.Courses.View)),
            Created(Permission.Create("ایجاد دوره‌ها", Permissions.Courses.Create)),
            Created(Permission.Create("ویرایش دوره‌ها", Permissions.Courses.Edit)),
            Created(Permission.Create("حذف دوره‌ها", Permissions.Courses.Delete)),
            // Category
            Created(Permission.Create("مشاهده دسته‌بندی‌ها", Permissions.Categories.View)),
            Created(Permission.Create("ایجاد دسته‌بندی‌ها", Permissions.Categories.Create)),
            Created(Permission.Create("ویرایش دسته‌بندی‌ها", Permissions.Categories.Edit)),
            Created(Permission.Create("حذف دسته‌بندی‌ها", Permissions.Categories.Delete)),
            // User
            Created(Permission.Create("مشاهده کاربران", Permissions.Users.View)),
            Created(Permission.Create("ایجاد کاربران", Permissions.Users.Create)),
            Created(Permission.Create("ویرایش کاربران", Permissions.Users.Edit)),
            Created(Permission.Create("حذف کاربران", Permissions.Users.Delete)),
            // Role
            Created(Permission.Create("مشاهده نقش‌ها", Permissions.Roles.View)),
            Created(Permission.Create("ایجاد نقش‌ها", Permissions.Roles.Create)),
            Created(Permission.Create("ویرایش نقش‌ها", Permissions.Roles.Edit)),
            Created(Permission.Create("حذف نقش‌ها", Permissions.Roles.Delete)),
            // Permission
            Created(Permission.Create("مشاهده مجوزها", Permissions.PermissionManagement.View)),
            Created(Permission.Create("ایجاد مجوزها", Permissions.PermissionManagement.Create)),
            Created(Permission.Create("ویرایش مجوزها", Permissions.PermissionManagement.Edit)),
            Created(Permission.Create("حذف مجوزها", Permissions.PermissionManagement.Delete)),
            // Order
            Created(Permission.Create("مشاهده سفارش‌ها", Permissions.Orders.View)),
            // Payment
            Created(Permission.Create("مشاهده پرداخت‌ها", Permissions.Payments.View)),
            // Invoice
            Created(Permission.Create("مشاهده فاکتورها", Permissions.Invoices.View)),
            // Coupon
            Created(Permission.Create("مشاهده کدهای تخفیف", Permissions.Coupons.View)),
            Created(Permission.Create("ایجاد کدهای تخفیف", Permissions.Coupons.Create)),
            Created(Permission.Create("ویرایش کدهای تخفیف", Permissions.Coupons.Edit)),
            Created(Permission.Create("حذف کدهای تخفیف", Permissions.Coupons.Delete)),
            // Blog
            Created(Permission.Create("مشاهده وبلاگ‌ها", Permissions.Blogs.View)),
            Created(Permission.Create("ایجاد وبلاگ‌ها", Permissions.Blogs.Create)),
            Created(Permission.Create("ویرایش وبلاگ‌ها", Permissions.Blogs.Edit)),
            Created(Permission.Create("حذف وبلاگ‌ها", Permissions.Blogs.Delete)),
            // Blog category (the taxonomy, not the posts)
            Created(Permission.Create("مشاهده دسته‌بندی‌های مقالات", Permissions.BlogCategories.View)),
            Created(Permission.Create("ایجاد دسته‌بندی‌های مقالات", Permissions.BlogCategories.Create)),
            Created(Permission.Create("ویرایش دسته‌بندی‌های مقالات", Permissions.BlogCategories.Edit)),
            Created(Permission.Create("حذف دسته‌بندی‌های مقالات", Permissions.BlogCategories.Delete)),
            // Faq (site FAQs, not the course-scoped ones)
            Created(Permission.Create("مشاهده سوالات متداول", Permissions.Faqs.View)),
            Created(Permission.Create("ایجاد سوالات متداول", Permissions.Faqs.Create)),
            Created(Permission.Create("ویرایش سوالات متداول", Permissions.Faqs.Edit)),
            Created(Permission.Create("حذف سوالات متداول", Permissions.Faqs.Delete)),
            // Comment moderation (comments on courses and blog posts)
            Created(Permission.Create("مشاهده دیدگاه‌ها", Permissions.Comments.View)),
            Created(Permission.Create("حذف دیدگاه‌ها", Permissions.Comments.Delete)),
            // Setting
            Created(Permission.Create("مشاهده تنظیمات", Permissions.Settings.View)),
            Created(Permission.Create("ویرایش تنظیمات", Permissions.Settings.Edit)),
            // Support Ticketing
            Created(Permission.Create("مشاهده تیکت‌های پشتیبانی", Permissions.Tickets.View)),
            Created(Permission.Create("پاسخ‌گویی و مدیریت وضعیت تیکت‌ها", Permissions.Tickets.Reply)),
            Created(Permission.Create("حذف و بازیابی تیکت‌ها", Permissions.Tickets.Delete)),
            Created(Permission.Create("مدیریت دپارتمان‌ها و موضوعات پشتیبانی", Permissions.Tickets.DepartmentManage)),
            // Dashboard: the AdminPanelAccess policy of the whole admin area is pinned to this key,
            // so without it no account — not even the super admin — can open a single admin page.
            Created(Permission.Create("مشاهده داشبورد", Permissions.Dashboard.View)),
        ];

    /// <summary>Reads the entity out of a factory result.</summary>
    /// <typeparam name="TEntity">The entity the factory was building.</typeparam>
    /// <param name="result">The result of the entity factory.</param>
    /// <exception cref="InvalidOperationException">Thrown when the operation is not valid in the current state.</exception>
    /// <returns>The entity the factory produced.</returns>
    private static TEntity Created<TEntity>(Result<TEntity> result) =>
        result.IsFailure
            ? throw new InvalidOperationException(
                $"The seeded {typeof(TEntity).Name} is refused by its own invariants ({result.Error?.Code}).")
            : result.Data!;

    /// <summary>Seeds every default <see cref="SiteSetting"/> entry (General, SEO, Contact, Home) if absent.</summary>
    /// <param name="context">The scoped <see cref="WhylandDbContext"/> to insert missing settings into.</param>
    /// <returns>A task representing the idempotent site-settings seeding pass.</returns>
    private static async Task SeedSiteSettingsAsync(WhylandDbContext context)
    {
        var existingKeys = await context.SiteSettings
            .IgnoreQueryFilters()
            .Select(x => x.Key)
            .ToHashSetAsync(StringComparer.Ordinal);

        var catalog = CreateSeedSiteSettings();
        var missing = catalog
            .Where(x => !existingKeys.Contains(x.Key))
            .ToList();

        if (missing.Count == 0)
            return;

        await context.SiteSettings.AddRangeAsync(missing);
        await context.SaveChangesAsync();
    }

    /// <summary>Builds the shipped default catalog of <see cref="SiteSetting"/> entities across all four groups.</summary>
    /// <returns>Read-only list of validated default <see cref="SiteSetting"/> instances.</returns>
    private static IReadOnlyList<SiteSetting> CreateSeedSiteSettings() =>
    [
        // General
        Created(SiteSetting.Create(SiteSettingKeys.SiteTitle, SiteSettingsSnapshotDto.DefaultSiteTitle, SettingGroup.General, SettingDataType.String, true, "نام یا عنوان اصلی وب‌سایت و برند")),
        Created(SiteSetting.Create(SiteSettingKeys.SiteDescription, SiteSettingsSnapshotDto.DefaultSiteDescription, SettingGroup.General, SettingDataType.String, true, "توضیحات کوتاه سایت در فوتر و صفحات عمومی")),
        Created(SiteSetting.Create(SiteSettingKeys.CopyrightText, SiteSettingsSnapshotDto.DefaultCopyrightText, SettingGroup.General, SettingDataType.String, true, "متن کپی‌رایت نمایش‌داده‌شده در فوتر سایت")),
        Created(SiteSetting.Create(SiteSettingKeys.LogoDark, SiteSettingsSnapshotDto.DefaultLogoDarkUrl, SettingGroup.General, SettingDataType.String, true, "آدرس فایل لوگوی اصلی (مناسب پس‌زمینه روشن و فاکتورها)")),
        Created(SiteSetting.Create(SiteSettingKeys.LogoLight, SiteSettingsSnapshotDto.DefaultLogoLightUrl, SettingGroup.General, SettingDataType.String, true, "آدرس فایل لوگوی روشن (مناسب تم تیره پنل مدیریت)")),
        Created(SiteSetting.Create(SiteSettingKeys.Favicon, SiteSettingsSnapshotDto.DefaultFaviconUrl, SettingGroup.General, SettingDataType.String, true, "آدرس فایل آیکون تب مرورگر (Favicon)")),

        // SEO
        Created(SiteSetting.Create(SiteSettingKeys.MetaTitle, SiteSettingsSnapshotDto.DefaultMetaTitle, SettingGroup.SEO, SettingDataType.String, true, "عنوان پیش‌فرض متای سئو (Title Tag)")),
        Created(SiteSetting.Create(SiteSettingKeys.MetaDescription, SiteSettingsSnapshotDto.DefaultMetaDescription, SettingGroup.SEO, SettingDataType.String, true, "توضیحات متای پیش‌فرض سئو برای موتورهای جستجو")),
        Created(SiteSetting.Create(SiteSettingKeys.MetaKeywords, SiteSettingsSnapshotDto.DefaultMetaKeywords, SettingGroup.SEO, SettingDataType.String, true, "کلمات کلیدی متای سئو (جداشده با ویرگول)")),
        Created(SiteSetting.Create(SiteSettingKeys.OgImage, SiteSettingsSnapshotDto.DefaultOgImageUrl, SettingGroup.SEO, SettingDataType.String, true, "تصویر پیش‌فرض اشتراک‌گذاری در شبکه‌های اجتماعی (Open Graph)")),

        // Contact
        Created(SiteSetting.Create(SiteSettingKeys.ContactIntro, SiteSettingsSnapshotDto.DefaultContactIntro, SettingGroup.Contact, SettingDataType.String, true, "متن معرفی بالای صفحه تماس با ما")),
        Created(SiteSetting.Create(SiteSettingKeys.Phone, SiteSettingsSnapshotDto.DefaultPhone, SettingGroup.Contact, SettingDataType.String, true, "شماره تلفن تماس و پشتیبانی")),
        Created(SiteSetting.Create(SiteSettingKeys.SupportHours, SiteSettingsSnapshotDto.DefaultSupportHours, SettingGroup.Contact, SettingDataType.String, true, "ساعات کاری و پاسخگویی تلفنی")),
        Created(SiteSetting.Create(SiteSettingKeys.Email, SiteSettingsSnapshotDto.DefaultEmail, SettingGroup.Contact, SettingDataType.String, true, "نشانی ایمیل پشتیبانی و ارتباط")),
        Created(SiteSetting.Create(SiteSettingKeys.EmailResponseTime, SiteSettingsSnapshotDto.DefaultEmailResponseTime, SettingGroup.Contact, SettingDataType.String, true, "زمان معمول پاسخگویی به ایمیل‌ها")),
        Created(SiteSetting.Create(SiteSettingKeys.Address, SiteSettingsSnapshotDto.DefaultAddress, SettingGroup.Contact, SettingDataType.String, true, "نشانی دفتر یا آموزشگاه")),
        Created(SiteSetting.Create(SiteSettingKeys.MapEmbedUrl, SiteSettingsSnapshotDto.DefaultMapEmbedUrl, SettingGroup.Contact, SettingDataType.String, true, "لینک Embed نقشه برای نمایش در صفحه تماس")),
        Created(SiteSetting.Create(SiteSettingKeys.SocialTelegram, SiteSettingsSnapshotDto.DefaultSocialTelegram, SettingGroup.Contact, SettingDataType.String, true, "لینک کانال یا پشتیبانی تلگرام")),
        Created(SiteSetting.Create(SiteSettingKeys.SocialInstagram, SiteSettingsSnapshotDto.DefaultSocialInstagram, SettingGroup.Contact, SettingDataType.String, true, "لینک صفحه اینستاگرام")),
        Created(SiteSetting.Create(SiteSettingKeys.SocialLinkedIn, SiteSettingsSnapshotDto.DefaultSocialLinkedIn, SettingGroup.Contact, SettingDataType.String, true, "لینک صفحه لینکدین")),
        Created(SiteSetting.Create(SiteSettingKeys.SocialYouTube, SiteSettingsSnapshotDto.DefaultSocialYouTube, SettingGroup.Contact, SettingDataType.String, true, "لینک کانال یوتیوب یا آپارات")),

        // Home
        Created(SiteSetting.Create(SiteSettingKeys.HeroEyebrow, SiteSettingsSnapshotDto.DefaultHeroEyebrow, SettingGroup.Home, SettingDataType.String, true, "متن کوتاه بالای تیتر اصلی صفحه خانه")),
        Created(SiteSetting.Create(SiteSettingKeys.HeroTitle, SiteSettingsSnapshotDto.DefaultHeroTitle, SettingGroup.Home, SettingDataType.String, true, "تیتر اصلی بخش اول صفحه خانه (Hero)")),
        Created(SiteSetting.Create(SiteSettingKeys.HeroSubtitle, SiteSettingsSnapshotDto.DefaultHeroSubtitle, SettingGroup.Home, SettingDataType.String, true, "توضیحات زیر تیتر اصلی صفحه خانه")),
        Created(SiteSetting.Create(SiteSettingKeys.HeroCtaText, SiteSettingsSnapshotDto.DefaultHeroCtaText, SettingGroup.Home, SettingDataType.String, true, "متن دکمه فراخوان بخش اصلی صفحه خانه")),
        Created(SiteSetting.Create(SiteSettingKeys.FeaturedCoursesTitle, SiteSettingsSnapshotDto.DefaultFeaturedCoursesTitle, SettingGroup.Home, SettingDataType.String, true, "عنوان بخش دوره‌های ویژه")),
        Created(SiteSetting.Create(SiteSettingKeys.FeaturedCoursesSubtitle, SiteSettingsSnapshotDto.DefaultFeaturedCoursesSubtitle, SettingGroup.Home, SettingDataType.String, true, "زیرعنوان بخش دوره‌های ویژه")),
        Created(SiteSetting.Create(SiteSettingKeys.LmsTitle, SiteSettingsSnapshotDto.DefaultLmsTitle, SettingGroup.Home, SettingDataType.String, true, "عنوان بخش معرفی ویژگی‌های سامانه یادگیری (LMS)")),
        Created(SiteSetting.Create(SiteSettingKeys.LmsDescription, SiteSettingsSnapshotDto.DefaultLmsDescription, SettingGroup.Home, SettingDataType.String, true, "توضیحات بخش معرفی ویژگی‌های سامانه یادگیری (LMS)")),
        Created(SiteSetting.Create(SiteSettingKeys.LmsFeature1, SiteSettingsSnapshotDto.DefaultLmsFeature1, SettingGroup.Home, SettingDataType.String, true, "ویژگی اول سامانه یادگیری")),
        Created(SiteSetting.Create(SiteSettingKeys.LmsFeature2, SiteSettingsSnapshotDto.DefaultLmsFeature2, SettingGroup.Home, SettingDataType.String, true, "ویژگی دوم سامانه یادگیری")),
        Created(SiteSetting.Create(SiteSettingKeys.LmsFeature3, SiteSettingsSnapshotDto.DefaultLmsFeature3, SettingGroup.Home, SettingDataType.String, true, "ویژگی سوم سامانه یادگیری")),
        Created(SiteSetting.Create(SiteSettingKeys.LmsCtaText, SiteSettingsSnapshotDto.DefaultLmsCtaText, SettingGroup.Home, SettingDataType.String, true, "متن دکمه بخش معرفی سامانه یادگیری")),
        Created(SiteSetting.Create(SiteSettingKeys.AcademyTitle, SiteSettingsSnapshotDto.DefaultAcademyTitle, SettingGroup.Home, SettingDataType.String, true, "عنوان بنر دعوت به ثبت‌نام آکادمی")),
        Created(SiteSetting.Create(SiteSettingKeys.AcademyStudentCta, SiteSettingsSnapshotDto.DefaultAcademyStudentCta, SettingGroup.Home, SettingDataType.String, true, "متن دکمه اول بنر آکادمی (دانشجو)")),
        Created(SiteSetting.Create(SiteSettingKeys.AcademyInstructorCta, SiteSettingsSnapshotDto.DefaultAcademyInstructorCta, SettingGroup.Home, SettingDataType.String, true, "متن دکمه دوم بنر آکادمی (مدرس)")),
        Created(SiteSetting.Create(SiteSettingKeys.BlogTitle, SiteSettingsSnapshotDto.DefaultBlogTitle, SettingGroup.Home, SettingDataType.String, true, "عنوان بخش آخرین مقالات")),
        Created(SiteSetting.Create(SiteSettingKeys.BlogSubtitle, SiteSettingsSnapshotDto.DefaultBlogSubtitle, SettingGroup.Home, SettingDataType.String, true, "زیرعنوان بخش آخرین مقالات")),
    ];

    /// <summary>Seeds the default support departments and their initial prioritized topics when no departments exist yet.</summary>
    /// <param name="context">The database context.</param>
    private static async Task SeedSupportCatalogAsync(WhylandDbContext context)
    {
        if (await context.TicketDepartments.IgnoreQueryFilters().AnyAsync())
            return;

        var technical = Created(TicketDepartment.Create(
            "پشتیبانی فنی",
            "مشکلات پخش ویدیو، دانلود فایل‌های پیوست و خطاهای فنی سایت",
            isActive: true,
            displayOrder: 1));

        var financial = Created(TicketDepartment.Create(
            "امور مالی و پرداخت",
            "پیگیری تراکنش‌های بانکی، فعال‌سازی دوره پس از خرید، کد تخفیف و فاکتور",
            isActive: true,
            displayOrder: 2));

        var account = Created(TicketDepartment.Create(
            "حساب کاربری",
            "مشکلات ورود، دریافت کد تأیید پیامکی و ویرایش اطلاعات پروفایل",
            isActive: true,
            displayOrder: 3));

        await context.TicketDepartments.AddRangeAsync([technical, financial, account]);
        await context.SaveChangesAsync();

        var topics = new List<TicketTopic>
        {
            Created(TicketTopic.Create(technical.Id, "مشکل در پخش ویدیو یا دانلود پیوست", TicketPriority.High, isActive: true, displayOrder: 1)),
            Created(TicketTopic.Create(technical.Id, "خطا در عملکرد صفحات سایت", TicketPriority.Normal, isActive: true, displayOrder: 2)),
            Created(TicketTopic.Create(technical.Id, "سؤال فنی عمومی", TicketPriority.Low, isActive: true, displayOrder: 3)),

            Created(TicketTopic.Create(financial.Id, "پرداخت موفق اما دوره فعال نشده", TicketPriority.High, isActive: true, displayOrder: 1)),
            Created(TicketTopic.Create(financial.Id, "مشکل در درگاه پرداخت یا کد تخفیف", TicketPriority.Normal, isActive: true, displayOrder: 2)),
            Created(TicketTopic.Create(financial.Id, "درخواست یا سؤال درباره فاکتور", TicketPriority.Low, isActive: true, displayOrder: 3)),

            Created(TicketTopic.Create(account.Id, "مشکل در ورود یا دریافت کد تأیید", TicketPriority.High, isActive: true, displayOrder: 1)),
            Created(TicketTopic.Create(account.Id, "ویرایش اطلاعات حساب کاربری", TicketPriority.Low, isActive: true, displayOrder: 2)),
        };

        await context.TicketTopics.AddRangeAsync(topics);
        await context.SaveChangesAsync();
    }
    #endregion
}

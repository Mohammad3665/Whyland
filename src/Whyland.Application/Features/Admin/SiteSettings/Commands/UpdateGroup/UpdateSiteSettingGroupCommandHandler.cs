using Microsoft.Extensions.Logging;
using Whyland.Application.Common.Abstractions.Caching;
using Whyland.Application.Features.Admin.SiteSettings.Queries.GetByGroup;
using Whyland.Shared.Constants;
using Whyland.Shared.Dtos.Settings;

namespace Whyland.Application.Features.Admin.SiteSettings.Commands.UpdateGroup;

/// <summary>
/// Handles <see cref="UpdateSiteSettingGroupCommand"/> by validating keys against the canonical group
/// catalog, saving newly uploaded images, updating or creating tracked <see cref="SiteSetting"/> rows
/// within the Unit of Work, invalidating cached settings on commit, and deleting superseded uploads.
/// </summary>
/// <remarks>
/// Unrecognized keys or keys belonging to a different group are ignored so malformed requests cannot
/// inject arbitrary entries or overwrite another group's settings. Any newly saved image file is cleaned
/// up immediately if validation or database persistence fails, while old image files are deleted only
/// after the database commit succeeds.
/// </remarks>
/// <param name="unitOfWork">Unit of work coordinating EF Core writes and Dapper post-save readback.</param>
/// <param name="imageStorageService">Storage service persisting and removing uploaded settings images.</param>
/// <param name="cache">Application cache invalidated on successful commit.</param>
/// <param name="logger">Logger reporting non-fatal cleanup failures when deleting stale image files.</param>
public sealed class UpdateSiteSettingGroupCommandHandler(
    IUnitOfWork unitOfWork,
    IImageStorageService imageStorageService,
    ICacheService cache,
    ILogger<UpdateSiteSettingGroupCommandHandler> logger)
    : ICommandHandler<UpdateSiteSettingGroupCommand, SiteSettingGroupViewDto>
{
    #region Catalog Specification

    /// <summary>
    /// Metadata descriptor pairing each valid <c>SiteSetting</c> key with its owning group, default
    /// admin description, required constraint and image flag.
    /// </summary>
    /// <param name="Group">Owning <see cref="SettingGroup"/> section allowed to mutate this key.</param>
    /// <param name="Description">Human-readable description stored when creating missing rows.</param>
    /// <param name="Required">Whether saving a blank value is rejected by validation.</param>
    /// <param name="IsImage">Whether the key holds an uploaded/managed image path rather than plain text.</param>
    private sealed record SettingSpec(
        SettingGroup Group,
        string Description,
        bool Required = false,
        bool IsImage = false);

    /// <summary>
    /// Whitelist of every configurable key across all four settings groups and its validation rules.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, SettingSpec> Catalog =
        new Dictionary<string, SettingSpec>(StringComparer.Ordinal)
        {
            // General
            [SiteSettingKeys.SiteTitle] = new(SettingGroup.General, "نام یا عنوان اصلی وب‌سایت و برند", Required: true),
            [SiteSettingKeys.SiteDescription] = new(SettingGroup.General, "توضیحات کوتاه سایت در فوتر و صفحات عمومی"),
            [SiteSettingKeys.CopyrightText] = new(SettingGroup.General, "متن کپی‌رایت نمایش‌داده‌شده در فوتر سایت"),
            [SiteSettingKeys.LogoDark] = new(SettingGroup.General, "آدرس فایل لوگوی اصلی (مناسب پس‌زمینه روشن و فاکتورها)", IsImage: true),
            [SiteSettingKeys.LogoLight] = new(SettingGroup.General, "آدرس فایل لوگوی روشن (مناسب تم تیره پنل مدیریت)", IsImage: true),
            [SiteSettingKeys.Favicon] = new(SettingGroup.General, "آدرس فایل آیکون تب مرورگر (Favicon)", IsImage: true),

            // SEO
            [SiteSettingKeys.MetaTitle] = new(SettingGroup.SEO, "عنوان پیش‌فرض متای سئو (Title Tag)", Required: true),
            [SiteSettingKeys.MetaDescription] = new(SettingGroup.SEO, "توضیحات متای پیش‌فرض سئو برای موتورهای جستجو"),
            [SiteSettingKeys.MetaKeywords] = new(SettingGroup.SEO, "کلمات کلیدی متای سئو (جداشده با ویرگول)"),
            [SiteSettingKeys.OgImage] = new(SettingGroup.SEO, "تصویر پیش‌فرض اشتراک‌گذاری در شبکه‌های اجتماعی (Open Graph)", IsImage: true),

            // Contact
            [SiteSettingKeys.ContactIntro] = new(SettingGroup.Contact, "متن معرفی بالای صفحه تماس با ما"),
            [SiteSettingKeys.Phone] = new(SettingGroup.Contact, "شماره تلفن تماس و پشتیبانی"),
            [SiteSettingKeys.SupportHours] = new(SettingGroup.Contact, "ساعات کاری و پاسخگویی تلفنی"),
            [SiteSettingKeys.Email] = new(SettingGroup.Contact, "نشانی ایمیل پشتیبانی و ارتباط"),
            [SiteSettingKeys.EmailResponseTime] = new(SettingGroup.Contact, "زمان معمول پاسخگویی به ایمیل‌ها"),
            [SiteSettingKeys.Address] = new(SettingGroup.Contact, "نشانی دفتر یا آموزشگاه"),
            [SiteSettingKeys.MapEmbedUrl] = new(SettingGroup.Contact, "لینک Embed نقشه برای نمایش در صفحه تماس"),
            [SiteSettingKeys.SocialTelegram] = new(SettingGroup.Contact, "لینک کانال یا پشتیبانی تلگرام"),
            [SiteSettingKeys.SocialInstagram] = new(SettingGroup.Contact, "لینک صفحه اینستاگرام"),
            [SiteSettingKeys.SocialLinkedIn] = new(SettingGroup.Contact, "لینک صفحه لینکدین"),
            [SiteSettingKeys.SocialYouTube] = new(SettingGroup.Contact, "لینک کانال یوتیوب یا آپارات"),

            // Home
            [SiteSettingKeys.HeroEyebrow] = new(SettingGroup.Home, "متن کوتاه بالای تیتر اصلی صفحه خانه"),
            [SiteSettingKeys.HeroTitle] = new(SettingGroup.Home, "تیتر اصلی بخش اول صفحه خانه (Hero)", Required: true),
            [SiteSettingKeys.HeroSubtitle] = new(SettingGroup.Home, "توضیحات زیر تیتر اصلی صفحه خانه"),
            [SiteSettingKeys.HeroCtaText] = new(SettingGroup.Home, "متن دکمه فراخوان بخش اصلی صفحه خانه"),
            [SiteSettingKeys.FeaturedCoursesTitle] = new(SettingGroup.Home, "عنوان بخش دوره‌های ویژه"),
            [SiteSettingKeys.FeaturedCoursesSubtitle] = new(SettingGroup.Home, "زیرعنوان بخش دوره‌های ویژه"),
            [SiteSettingKeys.LmsTitle] = new(SettingGroup.Home, "عنوان بخش معرفی ویژگی‌های سامانه یادگیری (LMS)"),
            [SiteSettingKeys.LmsDescription] = new(SettingGroup.Home, "توضیحات بخش معرفی ویژگی‌های سامانه یادگیری (LMS)"),
            [SiteSettingKeys.LmsFeature1] = new(SettingGroup.Home, "ویژگی اول سامانه یادگیری"),
            [SiteSettingKeys.LmsFeature2] = new(SettingGroup.Home, "ویژگی دوم سامانه یادگیری"),
            [SiteSettingKeys.LmsFeature3] = new(SettingGroup.Home, "ویژگی سوم سامانه یادگیری"),
            [SiteSettingKeys.LmsCtaText] = new(SettingGroup.Home, "متن دکمه بخش معرفی سامانه یادگیری"),
            [SiteSettingKeys.AcademyTitle] = new(SettingGroup.Home, "عنوان بنر دعوت به ثبت‌نام آکادمی"),
            [SiteSettingKeys.AcademyStudentCta] = new(SettingGroup.Home, "متن دکمه اول بنر آکادمی (دانشجو)"),
            [SiteSettingKeys.AcademyInstructorCta] = new(SettingGroup.Home, "متن دکمه دوم بنر آکادمی (مدرس)"),
            [SiteSettingKeys.BlogTitle] = new(SettingGroup.Home, "عنوان بخش آخرین مقالات"),
            [SiteSettingKeys.BlogSubtitle] = new(SettingGroup.Home, "زیرعنوان بخش آخرین مقالات"),
        };

    #endregion

    #region Command Execution

    /// <summary>
    /// Validates and persists all text and image mutations for the specified settings group.
    /// </summary>
    /// <param name="command">The command carrying edited text values, uploaded image streams and cleared flags.</param>
    /// <param name="ct">A token to cancel the asynchronous execution.</param>
    /// <returns>
    /// The updated <see cref="SiteSettingGroupViewDto"/> on success, or a domain/storage failure result.
    /// </returns>
    public async Task<Result<SiteSettingGroupViewDto>> Handle(
        UpdateSiteSettingGroupCommand command,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(command.Group))
            return SiteSettingErrors.InvalidGroup();

        var existingRows = await unitOfWork.SiteSettingCommandRepository.GetByGroupAsync(command.Group, ct);
        var byKey = existingRows.ToDictionary(x => x.Key, StringComparer.Ordinal);

        var uploadedUrls = new List<string>();
        var staleUrls = new List<string>();

        // Stage text entries belonging to this group.
        foreach (var (key, rawValue) in command.Values)
        {
            if (!Catalog.TryGetValue(key, out var spec) || spec.Group != command.Group || spec.IsImage)
                continue;

            if (spec.Required && string.IsNullOrWhiteSpace(rawValue))
                return SiteSettingErrors.FieldRequired(key);

            var applied = await UpsertSettingValueAsync(byKey, key, rawValue, spec, ct);
            if (applied.IsFailure)
                return applied.Error;
        }

        // Stage explicitly cleared image slots (skipped if replaced by a fresh upload in the same request).
        foreach (var key in command.ClearedImageKeys)
        {
            if (!Catalog.TryGetValue(key, out var spec) || spec.Group != command.Group || !spec.IsImage)
                continue;

            if (command.ImageUploads.ContainsKey(key))
                continue;

            var oldValue = byKey.TryGetValue(key, out var row) ? row.Value : null;
            var applied = await UpsertSettingValueAsync(byKey, key, null, spec, ct);
            if (applied.IsFailure)
                return applied.Error;

            if (!string.IsNullOrWhiteSpace(oldValue))
                staleUrls.Add(oldValue);
        }

        // Store uploaded images and stage their generated public URLs.
        foreach (var (key, upload) in command.ImageUploads)
        {
            if (!Catalog.TryGetValue(key, out var spec) || spec.Group != command.Group || !spec.IsImage)
                continue;

            var stored = await SiteSettingImageStore.SaveAsync(imageStorageService, upload, ct);
            if (stored.IsFailure)
            {
                await CleanupUploadedAsync(uploadedUrls, ct);
                return stored.Error;
            }

            var newUrl = SiteSettingImageStore.ToPublicUrl(stored.Data!.RelativePath);
            uploadedUrls.Add(newUrl);

            var oldValue = byKey.TryGetValue(key, out var row) ? row.Value : null;
            var applied = await UpsertSettingValueAsync(byKey, key, newUrl, spec, ct);
            if (applied.IsFailure)
            {
                await CleanupUploadedAsync(uploadedUrls, ct);
                return applied.Error;
            }

            if (!string.IsNullOrWhiteSpace(oldValue))
                staleUrls.Add(oldValue);
        }

        var saveResult = await unitOfWork.SaveAsync(ct);
        if (saveResult.IsFailure)
        {
            await CleanupUploadedAsync(uploadedUrls, ct);
            return SiteSettingErrors.UpdateFailed();
        }

        // Delete superseded managed image files only after PostgreSQL commits cleanly.
        foreach (var oldUrl in staleUrls)
        {
            var deleteResult = await SiteSettingImageStore.DeleteByUrlAsync(imageStorageService, oldUrl, ct);
            if (deleteResult.IsFailure)
            {
                logger.LogWarning(
                    "Failed to delete obsolete site setting image {ImageUrl}: {ErrorCode}",
                    oldUrl,
                    deleteResult.Error.Code);
            }
        }

        await cache.InvalidateAsync<SiteSetting>(ct);

        var refreshed = await unitOfWork.SiteSettingQueryRepository.GetByGroupAsync(command.Group, ct);
        return GetSiteSettingsByGroupQueryHandler.ToGroupView(command.Group, refreshed);
    }

    /// <summary>
    /// Updates an existing tracked <see cref="SiteSetting"/> row or inserts a missing entry for a known key.
    /// </summary>
    /// <param name="byKey">Lookup dictionary of already loaded settings in the current group.</param>
    /// <param name="key">Canonical key being assigned.</param>
    /// <param name="value">Validated string or URL value to store.</param>
    /// <param name="spec">Catalog specification providing group and description metadata.</param>
    /// <param name="ct">A token to cancel the asynchronous repository write.</param>
    /// <returns><see cref="Result.Success"/> on valid mutation, or the domain validation error.</returns>
    private async Task<Result> UpsertSettingValueAsync(
        Dictionary<string, SiteSetting> byKey,
        string key,
        string? value,
        SettingSpec spec,
        CancellationToken ct)
    {
        if (byKey.TryGetValue(key, out var existing))
        {
            var updated = existing.UpdateValue(value);
            if (updated.IsFailure)
                return updated.Error;

            unitOfWork.SiteSettingCommandRepository.Update(existing);
            return Result.Success();
        }

        var created = SiteSetting.Create(
            key,
            value,
            spec.Group,
            SettingDataType.String,
            isPublic: true,
            description: spec.Description);

        if (created.IsFailure)
            return created.Error;

        await unitOfWork.SiteSettingCommandRepository.AddAsync(created.Data!, ct);
        byKey[key] = created.Data!;
        return Result.Success();
    }

    /// <summary>
    /// Rolls back newly written image files if saving any part of the group update fails.
    /// </summary>
    /// <param name="urls">Collection of URLs uploaded earlier during the current command execution.</param>
    /// <param name="ct">A token to cancel cleanup operations.</param>
    /// <returns>A task that completes once all orphaned uploads have been removed.</returns>
    private async Task CleanupUploadedAsync(IEnumerable<string> urls, CancellationToken ct)
    {
        foreach (var url in urls)
            await SiteSettingImageStore.DeleteByUrlAsync(imageStorageService, url, ct);
    }

    #endregion
}

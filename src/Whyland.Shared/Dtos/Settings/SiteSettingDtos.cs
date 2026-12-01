using Whyland.Shared.Constants;

namespace Whyland.Shared.Dtos.Settings;

/// <summary>
/// Full admin read row for one <c>SiteSetting</c> record inside a group.
/// </summary>
/// <remarks>
/// Includes audit timestamps and the resolved actor display name so admin cards can show when and
/// by whom each settings group was last updated.
/// </remarks>
/// <param name="Id">Unique persisted identifier of the setting entry.</param>
/// <param name="Key">Unique dot-delimited setting lookup key.</param>
/// <param name="Value">Current persisted value, or null when cleared/empty.</param>
/// <param name="Group">Numeric identifier of the owning setting group.</param>
/// <param name="DataType">Numeric identifier representing how <paramref name="Value"/> is interpreted.</param>
/// <param name="IsPublic">Whether the setting may be exposed to anonymous visitors.</param>
/// <param name="Description">Human-readable description explaining the setting's purpose.</param>
/// <param name="CreatedAt">UTC timestamp at which the entry was created.</param>
/// <param name="UpdatedAt">UTC timestamp of the latest update, or null if never edited since seed.</param>
/// <param name="LastModifiedByName">Display name (or fallback phone) of the actor who last touched the row, or null for system seeds.</param>
public sealed record SiteSettingItemDto(
    long Id,
    string Key,
    string? Value,
    int Group,
    int DataType,
    bool IsPublic,
    string? Description,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? LastModifiedByName);

/// <summary>
/// Minimal public read row returned for cached site configuration reads.
/// </summary>
/// <remarks>
/// Excludes internal admin audit fields so only lightweight public keys and values enter the
/// application cache snapshot.
/// </remarks>
/// <param name="Key">Unique dot-delimited setting lookup key.</param>
/// <param name="Value">Configured string value, or null when unset.</param>
/// <param name="Group">Numeric identifier of the owning setting group.</param>
/// <param name="DataType">Numeric identifier of the value format.</param>
public sealed record SiteSettingPublicItemDto(
    string Key,
    string? Value,
    int Group,
    int DataType);

/// <summary>
/// Represents one active root-level category displayed in the public footer navigation.
/// </summary>
/// <remarks>
/// Mapped straight to <c>/courses?category={Id}</c> links in the public layout footer column.
/// </remarks>
/// <param name="Id">Identifier of the root category passed as the <c>category</c> filter query.</param>
/// <param name="Name">Localized display title of the category.</param>
public sealed record FooterCategoryLinkDto(
    long Id,
    string Name);

/// <summary>
/// Admin view payload for one setting group, carrying its key/value dictionary and resolved audit stamp.
/// </summary>
/// <remarks>
/// Returned both when initially rendering an admin settings page and immediately after saving a
/// modal update via AJAX so the view can refresh in place without a full reload.
/// </remarks>
/// <param name="Group">Numeric identifier of the loaded setting group.</param>
/// <param name="Values">Dictionary mapping each key in the group to its current stored value.</param>
/// <param name="LastUpdatedAt">UTC timestamp of the newest update or seed in the group, if any.</param>
/// <param name="LastUpdatedByName">Resolved display name of the user responsible for <paramref name="LastUpdatedAt"/>.</param>
public sealed record SiteSettingGroupViewDto(
    int Group,
    IReadOnlyDictionary<string, string?> Values,
    DateTime? LastUpdatedAt,
    string? LastUpdatedByName);

/// <summary>
/// Strongly-typed snapshot of every public setting with shipped defaults as fallback when a key is empty or missing.
/// </summary>
/// <remarks>
/// Cached in distributed/in-memory cache via <c>SiteSettingsSnapshotReader</c> and invalidated on every
/// admin setting mutation so public layouts, landing pages, SEO metadata and invoice PDFs share a single
/// consistent view of site configuration.
/// </remarks>
public sealed class SiteSettingsSnapshotDto
{
    #region Shipped Default Constants

    /// <summary>Shipped fallback site title rendered before any admin customization.</summary>
    public const string DefaultSiteTitle = "وایلند";

    /// <summary>Shipped fallback site description shown in the footer.</summary>
    public const string DefaultSiteDescription = "پلتفرم آموزش آنلاین برنامه‌نویسی، طراحی وب و مهارت‌های دیجیتال با بهترین اساتید کشور و گواهینامه معتبر.";

    /// <summary>Shipped fallback footer copyright text.</summary>
    public const string DefaultCopyrightText = "توسعه یافته توسط استاد بزرگ محمدمهدی زنگنه(راشد)";

    /// <summary>Shipped fallback logo path used on light backgrounds and invoice views.</summary>
    public const string DefaultLogoDarkUrl = "/public/assets/images/logo.png";

    /// <summary>Shipped fallback logo path used in the dark admin sidebar theme.</summary>
    public const string DefaultLogoLightUrl = "/admin/assets/media/logos/logo-light.png";

    /// <summary>Shipped fallback favicon URL.</summary>
    public const string DefaultFaviconUrl = "/public/assets/images/fav-icon.png";

    /// <summary>Shipped fallback default HTML/SEO document title.</summary>
    public const string DefaultMetaTitle = "وایلند - پلتفرم آموزش آنلاین و یادگیری مهارت‌های دیجیتال";

    /// <summary>Shipped fallback SEO meta description.</summary>
    public const string DefaultMetaDescription = "یادگیری آنلاین برنامه‌نویسی، طراحی وب، UI/UX و مهارت‌های دیجیتال با دوره‌های پروژه‌محور و اساتید برجسته در آکادمی وایلند.";

    /// <summary>Shipped fallback SEO meta keywords list.</summary>
    public const string DefaultMetaKeywords = "آموزش برنامه‌نویسی, دوره آنلاین, طراحی وب, یادگیری دیجیتال, وایلند";

    /// <summary>Shipped fallback Open Graph social preview image URL.</summary>
    public const string DefaultOgImageUrl = "/public/assets/images/logo.png";

    /// <summary>Shipped fallback introduction paragraph for the Contact Us page.</summary>
    public const string DefaultContactIntro = "سوالی دارید یا نیاز به راهنمایی دارید؟ تیم پشتیبانی ما آماده پاسخگویی به شماست.";

    /// <summary>Shipped fallback support telephone number.</summary>
    public const string DefaultPhone = "۰۲۱-۱۲۳۴۵۶۷۸";

    /// <summary>Shipped fallback telephone support schedule text.</summary>
    public const string DefaultSupportHours = "شنبه تا پنج‌شنبه ۹ تا ۱۸";

    /// <summary>Shipped fallback support email address.</summary>
    public const string DefaultEmail = "info@whyland.ir";

    /// <summary>Shipped fallback email response turnaround note.</summary>
    public const string DefaultEmailResponseTime = "پاسخگویی در کمتر از ۲۴ ساعت";

    /// <summary>Shipped fallback office address.</summary>
    public const string DefaultAddress = "تهران، خیابان ولیعصر";

    /// <summary>Shipped fallback embedded map URL displayed on the Contact Us page.</summary>
    public const string DefaultMapEmbedUrl = "https://maps.google.com/maps?q=میدان+امام+خمینی+همدان&output=embed";

    /// <summary>Shipped fallback Telegram profile link displayed on the Contact Us page.</summary>
    public const string DefaultSocialTelegram = "https://t.me/Rashed128";

    /// <summary>Shipped fallback Instagram profile link displayed on the Contact Us page.</summary>
    public const string DefaultSocialInstagram = "https://instagram.com/mohammad_zanganeh.3665";

    /// <summary>Shipped fallback LinkedIn page link displayed on the Contact Us page.</summary>
    public const string DefaultSocialLinkedIn = "https://www.linkedin.com";

    /// <summary>Shipped fallback YouTube page link displayed on the Contact Us page.</summary>
    public const string DefaultSocialYouTube = "https://www.youtube.com";

    /// <summary>Shipped fallback home hero eyebrow text.</summary>
    public const string DefaultHeroEyebrow = "از بهترین‌ها بیاموزید";

    /// <summary>Shipped fallback home hero main headline.</summary>
    public const string DefaultHeroTitle = "ارتقای مهارت با دوره‌های آنلاین";

    /// <summary>Shipped fallback home hero subtitle paragraph.</summary>
    public const string DefaultHeroSubtitle = "ما به شما کمک می‌کنیم مهارت‌ها و دانش جدید را با سرعت بالا و به صورت حرفه‌ای بیاموزید.";

    /// <summary>Shipped fallback home hero button text.</summary>
    public const string DefaultHeroCtaText = "شروع دوره";

    /// <summary>Shipped fallback heading of the Featured Courses section.</summary>
    public const string DefaultFeaturedCoursesTitle = "دوره‌های ویژه";

    /// <summary>Shipped fallback subtitle of the Featured Courses section.</summary>
    public const string DefaultFeaturedCoursesSubtitle = "محبوب‌ترین دوره‌های ما را دنبال کنید";

    /// <summary>Shipped fallback heading of the LMS features section.</summary>
    public const string DefaultLmsTitle = "رشد مهارت‌های شما با LMS وایلند";

    /// <summary>Shipped fallback description paragraph of the LMS features section.</summary>
    public const string DefaultLmsDescription = "ما به شما کمک می‌کنیم تا مهارت‌ها و دانش جدیدی کسب کنید. سیستم جامع آموزش آنلاین ما مسیر یادگیری شما را هموارتر و سریع‌تر می‌سازد.";

    /// <summary>Shipped fallback first feature item in the LMS section.</summary>
    public const string DefaultLmsFeature1 = "گواهینامه معتبر پایان دوره";

    /// <summary>Shipped fallback second feature item in the LMS section.</summary>
    public const string DefaultLmsFeature2 = "دسترسی همیشگی و رایگان به برخی دوره‌ها";

    /// <summary>Shipped fallback third feature item in the LMS section.</summary>
    public const string DefaultLmsFeature3 = "بیش از ۱۰۰ دوره باکیفیت و پروژه‌محور";

    /// <summary>Shipped fallback CTA button text in the LMS section.</summary>
    public const string DefaultLmsCtaText = "مشاهده دوره‌ها";

    /// <summary>Shipped fallback heading in the Academy registration callout banner.</summary>
    public const string DefaultAcademyTitle = "همین امروز با LMS آکادمی شروع کنید";

    /// <summary>Shipped fallback student CTA label in the Academy banner.</summary>
    public const string DefaultAcademyStudentCta = "دانشجو هستم";

    /// <summary>Shipped fallback instructor CTA label in the Academy banner.</summary>
    public const string DefaultAcademyInstructorCta = "مدرس شوید";

    /// <summary>Shipped fallback heading of the Latest Articles section.</summary>
    public const string DefaultBlogTitle = "آخرین مقالات";

    /// <summary>Shipped fallback subtitle of the Latest Articles section.</summary>
    public const string DefaultBlogSubtitle = "جدیدترین مقالات و اخبار ما را بخوانید";

    #endregion

    #region Properties

    /// <summary>Configured site/brand title.</summary>
    public string SiteTitle { get; init; } = DefaultSiteTitle;

    /// <summary>Configured platform description displayed in the footer.</summary>
    public string SiteDescription { get; init; } = DefaultSiteDescription;

    /// <summary>Configured copyright notice rendered at the bottom of the public footer.</summary>
    public string CopyrightText { get; init; } = DefaultCopyrightText;

    /// <summary>Configured URL of the primary logo for light surfaces (public site &amp; invoices).</summary>
    public string LogoDarkUrl { get; init; } = DefaultLogoDarkUrl;

    /// <summary>Configured URL of the light logo for dark surfaces (admin dark sidebar).</summary>
    public string LogoLightUrl { get; init; } = DefaultLogoLightUrl;

    /// <summary>Configured URL of the browser tab favicon.</summary>
    public string FaviconUrl { get; init; } = DefaultFaviconUrl;

    /// <summary>Configured default document SEO title.</summary>
    public string MetaTitle { get; init; } = DefaultMetaTitle;

    /// <summary>Configured default SEO meta description.</summary>
    public string MetaDescription { get; init; } = DefaultMetaDescription;

    /// <summary>Configured default SEO meta keywords.</summary>
    public string MetaKeywords { get; init; } = DefaultMetaKeywords;

    /// <summary>Configured Open Graph share image URL.</summary>
    public string OgImageUrl { get; init; } = DefaultOgImageUrl;

    /// <summary>Configured introductory copy on the Contact Us page.</summary>
    public string ContactIntro { get; init; } = DefaultContactIntro;

    /// <summary>Configured support phone number.</summary>
    public string Phone { get; init; } = DefaultPhone;

    /// <summary>Configured telephone support working hours.</summary>
    public string SupportHours { get; init; } = DefaultSupportHours;

    /// <summary>Configured public support email address.</summary>
    public string Email { get; init; } = DefaultEmail;

    /// <summary>Configured expected email reply time.</summary>
    public string EmailResponseTime { get; init; } = DefaultEmailResponseTime;

    /// <summary>Configured office street address.</summary>
    public string Address { get; init; } = DefaultAddress;

    /// <summary>Optional embedded map iframe URL shown on the Contact Us page when configured.</summary>
    public string? MapEmbedUrl { get; init; } = DefaultMapEmbedUrl;

    /// <summary>Optional Telegram link displayed on the Contact Us page when configured.</summary>
    public string? SocialTelegram { get; init; } = DefaultSocialTelegram;

    /// <summary>Optional Instagram link displayed on the Contact Us page when configured.</summary>
    public string? SocialInstagram { get; init; } = DefaultSocialInstagram;

    /// <summary>Optional LinkedIn link displayed on the Contact Us page when configured.</summary>
    public string? SocialLinkedIn { get; init; } = DefaultSocialLinkedIn;

    /// <summary>Optional YouTube/Aparat link displayed on the Contact Us page when configured.</summary>
    public string? SocialYouTube { get; init; } = DefaultSocialYouTube;

    /// <summary>Configured eyebrow label above the hero headline.</summary>
    public string HeroEyebrow { get; init; } = DefaultHeroEyebrow;

    /// <summary>Configured main hero headline on the home page.</summary>
    public string HeroTitle { get; init; } = DefaultHeroTitle;

    /// <summary>Configured hero subtitle paragraph on the home page.</summary>
    public string HeroSubtitle { get; init; } = DefaultHeroSubtitle;

    /// <summary>Configured hero call-to-action button label.</summary>
    public string HeroCtaText { get; init; } = DefaultHeroCtaText;

    /// <summary>Configured Featured Courses section heading on the home page.</summary>
    public string FeaturedCoursesTitle { get; init; } = DefaultFeaturedCoursesTitle;

    /// <summary>Configured Featured Courses section subtitle on the home page.</summary>
    public string FeaturedCoursesSubtitle { get; init; } = DefaultFeaturedCoursesSubtitle;

    /// <summary>Configured LMS capability section heading on the home page.</summary>
    public string LmsTitle { get; init; } = DefaultLmsTitle;

    /// <summary>Configured LMS capability section description on the home page.</summary>
    public string LmsDescription { get; init; } = DefaultLmsDescription;

    /// <summary>Configured first LMS feature item on the home page.</summary>
    public string LmsFeature1 { get; init; } = DefaultLmsFeature1;

    /// <summary>Configured second LMS feature item on the home page.</summary>
    public string LmsFeature2 { get; init; } = DefaultLmsFeature2;

    /// <summary>Configured third LMS feature item on the home page.</summary>
    public string LmsFeature3 { get; init; } = DefaultLmsFeature3;

    /// <summary>Configured CTA button label inside the LMS section.</summary>
    public string LmsCtaText { get; init; } = DefaultLmsCtaText;

    /// <summary>Configured Academy banner headline on the home page.</summary>
    public string AcademyTitle { get; init; } = DefaultAcademyTitle;

    /// <summary>Configured student CTA button label inside the Academy banner.</summary>
    public string AcademyStudentCta { get; init; } = DefaultAcademyStudentCta;

    /// <summary>Configured instructor CTA button label inside the Academy banner.</summary>
    public string AcademyInstructorCta { get; init; } = DefaultAcademyInstructorCta;

    /// <summary>Configured Latest Articles section heading on the home page.</summary>
    public string BlogTitle { get; init; } = DefaultBlogTitle;

    /// <summary>Configured Latest Articles section subtitle on the home page.</summary>
    public string BlogSubtitle { get; init; } = DefaultBlogSubtitle;

    /// <summary>Singleton default snapshot used before DB overrides or if no persisted entries are present.</summary>
    public static SiteSettingsSnapshotDto Default { get; } = new();

    #endregion

    #region Mapping

    /// <summary>
    /// Materializes a strongly-typed <see cref="SiteSettingsSnapshotDto"/> from raw key/value pairs.
    /// </summary>
    /// <remarks>
    /// Required branding and copy properties transparently fall back to their shipped template defaults
    /// whenever the corresponding row is missing or cleared (e.g. resetting an uploaded logo back to the
    /// built-in logo), whereas strictly optional settings (such as map embed or social links) yield <c>null</c>
    /// when blank so the UI omits their widgets cleanly.
    /// </remarks>
    /// <param name="map">Read-only lookup dictionary of persisted public site setting keys and values.</param>
    /// <returns>A populated <see cref="SiteSettingsSnapshotDto"/> ready for layout, view and PDF rendering.</returns>
    public static SiteSettingsSnapshotDto FromValues(IReadOnlyDictionary<string, string?> map)
    {
        string NonEmpty(string key, string fallback) =>
            map.TryGetValue(key, out var raw) && !string.IsNullOrWhiteSpace(raw)
                ? raw.Trim()
                : fallback;

        string? Optional(string key) =>
            map.TryGetValue(key, out var raw) && !string.IsNullOrWhiteSpace(raw)
                ? raw.Trim()
                : null;

        return new SiteSettingsSnapshotDto
        {
            SiteTitle = NonEmpty(SiteSettingKeys.SiteTitle, DefaultSiteTitle),
            SiteDescription = NonEmpty(SiteSettingKeys.SiteDescription, DefaultSiteDescription),
            CopyrightText = NonEmpty(SiteSettingKeys.CopyrightText, DefaultCopyrightText),
            LogoDarkUrl = NonEmpty(SiteSettingKeys.LogoDark, DefaultLogoDarkUrl),
            LogoLightUrl = NonEmpty(SiteSettingKeys.LogoLight, DefaultLogoLightUrl),
            FaviconUrl = NonEmpty(SiteSettingKeys.Favicon, DefaultFaviconUrl),

            MetaTitle = NonEmpty(SiteSettingKeys.MetaTitle, DefaultMetaTitle),
            MetaDescription = NonEmpty(SiteSettingKeys.MetaDescription, DefaultMetaDescription),
            MetaKeywords = NonEmpty(SiteSettingKeys.MetaKeywords, DefaultMetaKeywords),
            OgImageUrl = NonEmpty(SiteSettingKeys.OgImage, DefaultOgImageUrl),

            ContactIntro = NonEmpty(SiteSettingKeys.ContactIntro, DefaultContactIntro),
            Phone = NonEmpty(SiteSettingKeys.Phone, DefaultPhone),
            SupportHours = NonEmpty(SiteSettingKeys.SupportHours, DefaultSupportHours),
            Email = NonEmpty(SiteSettingKeys.Email, DefaultEmail),
            EmailResponseTime = NonEmpty(SiteSettingKeys.EmailResponseTime, DefaultEmailResponseTime),
            Address = NonEmpty(SiteSettingKeys.Address, DefaultAddress),
            MapEmbedUrl = Optional(SiteSettingKeys.MapEmbedUrl),
            SocialTelegram = Optional(SiteSettingKeys.SocialTelegram),
            SocialInstagram = Optional(SiteSettingKeys.SocialInstagram),
            SocialLinkedIn = Optional(SiteSettingKeys.SocialLinkedIn),
            SocialYouTube = Optional(SiteSettingKeys.SocialYouTube),

            HeroEyebrow = NonEmpty(SiteSettingKeys.HeroEyebrow, DefaultHeroEyebrow),
            HeroTitle = NonEmpty(SiteSettingKeys.HeroTitle, DefaultHeroTitle),
            HeroSubtitle = NonEmpty(SiteSettingKeys.HeroSubtitle, DefaultHeroSubtitle),
            HeroCtaText = NonEmpty(SiteSettingKeys.HeroCtaText, DefaultHeroCtaText),
            FeaturedCoursesTitle = NonEmpty(SiteSettingKeys.FeaturedCoursesTitle, DefaultFeaturedCoursesTitle),
            FeaturedCoursesSubtitle = NonEmpty(SiteSettingKeys.FeaturedCoursesSubtitle, DefaultFeaturedCoursesSubtitle),
            LmsTitle = NonEmpty(SiteSettingKeys.LmsTitle, DefaultLmsTitle),
            LmsDescription = NonEmpty(SiteSettingKeys.LmsDescription, DefaultLmsDescription),
            LmsFeature1 = NonEmpty(SiteSettingKeys.LmsFeature1, DefaultLmsFeature1),
            LmsFeature2 = NonEmpty(SiteSettingKeys.LmsFeature2, DefaultLmsFeature2),
            LmsFeature3 = NonEmpty(SiteSettingKeys.LmsFeature3, DefaultLmsFeature3),
            LmsCtaText = NonEmpty(SiteSettingKeys.LmsCtaText, DefaultLmsCtaText),
            AcademyTitle = NonEmpty(SiteSettingKeys.AcademyTitle, DefaultAcademyTitle),
            AcademyStudentCta = NonEmpty(SiteSettingKeys.AcademyStudentCta, DefaultAcademyStudentCta),
            AcademyInstructorCta = NonEmpty(SiteSettingKeys.AcademyInstructorCta, DefaultAcademyInstructorCta),
            BlogTitle = NonEmpty(SiteSettingKeys.BlogTitle, DefaultBlogTitle),
            BlogSubtitle = NonEmpty(SiteSettingKeys.BlogSubtitle, DefaultBlogSubtitle),
        };
    }

    #endregion
}

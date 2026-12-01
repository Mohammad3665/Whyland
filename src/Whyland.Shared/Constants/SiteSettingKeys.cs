namespace Whyland.Shared.Constants;

/// <summary>
/// Canonical lookup keys for all seeded <c>SiteSetting</c> entries (s4.11).
/// </summary>
/// <remarks>
/// Keeping every key name in a single shared catalog guarantees that the database seeder,
/// admin command handlers, invoice PDF renderers and public Razor views always address the
/// exact same persisted rows without risking string drift across layers.
/// </remarks>
public static class SiteSettingKeys
{
    #region Group 0: General

    /// <summary>Primary brand and website display name shown in headers, titles, and invoices.</summary>
    public const string SiteTitle = "site.title";

    /// <summary>Short summary describing the platform in the public footer and shared layouts.</summary>
    public const string SiteDescription = "site.description";

    /// <summary>Copyright notice rendered at the bottom of the public footer.</summary>
    public const string CopyrightText = "site.copyright_text";

    /// <summary>Primary dark/colored logo URL suited for light backgrounds (public header, footer, light admin sidebar, invoices).</summary>
    public const string LogoDark = "site.logo_dark";

    /// <summary>Light/inverted logo URL suited for dark backgrounds (dark admin sidebar).</summary>
    public const string LogoLight = "site.logo_light";

    /// <summary>Browser tab favicon image URL used in both the public and admin layouts.</summary>
    public const string Favicon = "site.favicon";

    #endregion

    #region Group 1: SEO

    /// <summary>Default HTML document title used on the home page and pages without a custom title.</summary>
    public const string MetaTitle = "seo.meta_title";

    /// <summary>Default meta description emitted into the public <c>&lt;head&gt;</c> tag.</summary>
    public const string MetaDescription = "seo.meta_description";

    /// <summary>Default comma-separated meta keywords emitted into the public <c>&lt;head&gt;</c> tag.</summary>
    public const string MetaKeywords = "seo.meta_keywords";

    /// <summary>Default Open Graph share image URL emitted as <c>og:image</c>.</summary>
    public const string OgImage = "seo.og_image";

    #endregion

    #region Group 2: Contact

    /// <summary>Introductory paragraph displayed at the top of the public Contact Us page.</summary>
    public const string ContactIntro = "contact.intro";

    /// <summary>Support telephone number displayed in the Contact Us page and public footer.</summary>
    public const string Phone = "contact.phone";

    /// <summary>Working days and hours of telephone support displayed on the Contact Us page.</summary>
    public const string SupportHours = "contact.support_hours";

    /// <summary>Support email address displayed in the Contact Us page and public footer.</summary>
    public const string Email = "contact.email";

    /// <summary>Typical email turnaround expectation displayed beneath the support email.</summary>
    public const string EmailResponseTime = "contact.email_response_time";

    /// <summary>Physical mailing or office address displayed in the Contact Us page and footer.</summary>
    public const string Address = "contact.address";

    /// <summary>Optional iframe embed URL (e.g. Google Maps / Neshan) rendered on the Contact Us page.</summary>
    public const string MapEmbedUrl = "contact.map_embed_url";

    /// <summary>Optional Telegram channel or support profile URL shown on the Contact Us page.</summary>
    public const string SocialTelegram = "contact.social_telegram";

    /// <summary>Optional Instagram page URL shown on the Contact Us page.</summary>
    public const string SocialInstagram = "contact.social_instagram";

    /// <summary>Optional LinkedIn company profile URL shown on the Contact Us page.</summary>
    public const string SocialLinkedIn = "contact.social_linkedin";

    /// <summary>Optional YouTube or Aparat channel URL shown on the Contact Us page.</summary>
    public const string SocialYouTube = "contact.social_youtube";

    #endregion

    #region Group 3: Home

    /// <summary>Short eyebrow slogan shown above the hero headline on the home page.</summary>
    public const string HeroEyebrow = "home.hero_eyebrow";

    /// <summary>Primary headline (`&lt;h1&gt;`) rendered in the home page hero banner.</summary>
    public const string HeroTitle = "home.hero_title";

    /// <summary>Supporting subtitle paragraph rendered under the home hero headline.</summary>
    public const string HeroSubtitle = "home.hero_subtitle";

    /// <summary>Label text inside the primary hero call-to-action button.</summary>
    public const string HeroCtaText = "home.hero_cta_text";

    /// <summary>Heading of the Featured Courses section on the home page.</summary>
    public const string FeaturedCoursesTitle = "home.featured_courses_title";

    /// <summary>Subtitle beneath the Featured Courses section heading on the home page.</summary>
    public const string FeaturedCoursesSubtitle = "home.featured_courses_subtitle";

    /// <summary>Heading of the LMS capability showcase section on the home page.</summary>
    public const string LmsTitle = "home.lms_title";

    /// <summary>Description paragraph of the LMS capability showcase section on the home page.</summary>
    public const string LmsDescription = "home.lms_description";

    /// <summary>First checklist highlight item in the LMS capability showcase section.</summary>
    public const string LmsFeature1 = "home.lms_feature_1";

    /// <summary>Second checklist highlight item in the LMS capability showcase section.</summary>
    public const string LmsFeature2 = "home.lms_feature_2";

    /// <summary>Third checklist highlight item in the LMS capability showcase section.</summary>
    public const string LmsFeature3 = "home.lms_feature_3";

    /// <summary>Button label rendered under the LMS features checklist.</summary>
    public const string LmsCtaText = "home.lms_cta_text";

    /// <summary>Headline of the Academy signup banner on the home page.</summary>
    public const string AcademyTitle = "home.academy_title";

    /// <summary>Label of the student-facing CTA button inside the Academy banner.</summary>
    public const string AcademyStudentCta = "home.academy_student_cta";

    /// <summary>Label of the instructor-facing CTA button inside the Academy banner.</summary>
    public const string AcademyInstructorCta = "home.academy_instructor_cta";

    /// <summary>Heading of the Latest Blog Articles section on the home page.</summary>
    public const string BlogTitle = "home.blog_title";

    /// <summary>Subtitle beneath the Latest Blog Articles heading on the home page.</summary>
    public const string BlogSubtitle = "home.blog_subtitle";

    #endregion
}

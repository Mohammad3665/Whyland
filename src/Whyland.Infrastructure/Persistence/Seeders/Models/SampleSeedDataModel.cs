using Whyland.Domain.Model.Interactions.Comment.Entities;

namespace Whyland.Infrastructure.Persistence.Seeders.Models;

/// <summary>
/// Root JSON document model used to populate the database with realistic sample records across all
/// business modules when configuration-driven data seeding is enabled.
/// </summary>
/// <remarks>
/// String <c>Key</c> properties on each seed entry act solely as symbolic foreign-key references within
/// the JSON file so entities can be wired together cleanly before database identifiers are generated.
/// </remarks>
public sealed class SampleSeedDataModel
{
    /// <summary>
    /// Shared plaintext password hashed once via <see cref="IPasswordHashService"/> for all seeded user accounts.
    /// </summary>
    /// <remarks>
    /// Development sample credential only; must never be used as a real account password in production.
    /// </remarks>
    public string DefaultPassword { get; set; } = "Whyland@1234";

    /// <summary>
    /// Sample user accounts along with their personal profile details.
    /// </summary>
    public List<SeedUserModel> Users { get; set; } = [];

    /// <summary>
    /// Teaching profiles attached to users who publish or instruct courses.
    /// </summary>
    public List<SeedInstructorProfileModel> InstructorProfiles { get; set; } = [];

    /// <summary>
    /// Hierarchical course categories (up to three levels deep and three children per parent).
    /// </summary>
    public List<SeedCategoryModel> Categories { get; set; } = [];

    /// <summary>
    /// Sample courses with pricing, display flags, and category/instructor assignments.
    /// </summary>
    public List<SeedCourseModel> Courses { get; set; } = [];

    /// <summary>
    /// Curriculum sections grouped under seeded courses.
    /// </summary>
    public List<SeedCourseSectionModel> CourseSections { get; set; } = [];

    /// <summary>
    /// Individual lessons attached to course sections, linked to public Aparat video URLs.
    /// </summary>
    public List<SeedEpisodeModel> Episodes { get; set; } = [];

    /// <summary>
    /// Downloadable study resources attached to episodes.
    /// </summary>
    public List<SeedEpisodeAttachmentModel> EpisodeAttachments { get; set; } = [];

    /// <summary>
    /// Frequently asked questions specific to individual courses.
    /// </summary>
    public List<SeedCourseFaqModel> CourseFaqs { get; set; } = [];

    /// <summary>
    /// Hierarchical article categories for the public blog.
    /// </summary>
    public List<SeedBlogCategoryModel> BlogCategories { get; set; } = [];

    /// <summary>
    /// Technical articles published on the public blog.
    /// </summary>
    public List<SeedBlogPostModel> BlogPosts { get; set; } = [];

    /// <summary>
    /// Global frequently asked questions shown on the public FAQ and landing pages.
    /// </summary>
    public List<SeedFaqModel> Faqs { get; set; } = [];

    /// <summary>
    /// Discount coupons (percentage and fixed-amount) available during checkout.
    /// </summary>
    public List<SeedCouponModel> Coupons { get; set; } = [];

    /// <summary>
    /// Historical customer orders paired with their line items.
    /// </summary>
    public List<SeedOrderModel> Orders { get; set; } = [];

    /// <summary>
    /// Payment gateway settlement attempts associated with seeded orders.
    /// </summary>
    public List<SeedPaymentModel> Payments { get; set; } = [];

    /// <summary>
    /// Printable purchase invoices issued for settled payments.
    /// </summary>
    public List<SeedInvoiceModel> Invoices { get; set; } = [];

    /// <summary>
    /// Permanent course enrollment records unlocked by settled orders.
    /// </summary>
    public List<SeedUserCourseModel> UserCourses { get; set; } = [];

    /// <summary>
    /// Episode viewing progress records capturing in-progress and completed lessons.
    /// </summary>
    public List<SeedUserEpisodeProgressModel> UserEpisodeProgresses { get; set; } = [];

    /// <summary>
    /// User wishlist / favorite course entries.
    /// </summary>
    public List<SeedFavoriteCourseModel> FavoriteCourses { get; set; } = [];

    /// <summary>
    /// User questions, reviews, and instructor replies posted on courses and blog articles.
    /// </summary>
    public List<SeedCommentModel> Comments { get; set; } = [];
}

/// <summary>
/// Seed schema representing a <see cref="User"/> and its one-to-one <see cref="UserProfile"/>.
/// </summary>
public sealed class SeedUserModel
{
    /// <summary>
    /// Symbolic key referenced by instructors, blog posts, orders, enrollments, and comments.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// User given name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// User family name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Unique Iranian mobile phone number used for sign-in and lookup.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// Unique e-mail address associated with the user account.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Whether the seeded account is permitted to authenticate.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Optional birth date stored on <see cref="UserProfile"/>.
    /// </summary>
    public DateOnly? BirthDate { get; set; }

    /// <summary>
    /// Optional gender stored on <see cref="UserProfile"/>.
    /// </summary>
    public Gender? Gender { get; set; }

    /// <summary>
    /// Relative avatar path under <c>wwwroot/seeding/users/</c> (e.g. <c>/seeding/users/1.jpg</c>).
    /// </summary>
    public string? Avatar { get; set; }
}

/// <summary>
/// Seed schema representing an <see cref="InstructorProfile"/> linked to an existing user.
/// </summary>
public sealed class SeedInstructorProfileModel
{
    /// <summary>
    /// Symbolic key referenced by courses taught by this instructor.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the owning <see cref="SeedUserModel"/>.
    /// </summary>
    public string UserKey { get; set; } = string.Empty;

    /// <summary>
    /// Relative instructor portrait path under <c>wwwroot/seeding/instructors/</c>.
    /// </summary>
    public string? ProfileImage { get; set; }

    /// <summary>
    /// Concise summary displayed on course and instructor cards.
    /// </summary>
    public string? Bio { get; set; }

    /// <summary>
    /// Extended teaching biography displayed on profile views.
    /// </summary>
    public string? Biography { get; set; }

    /// <summary>
    /// Primary technical specialization label.
    /// </summary>
    public string? Specialization { get; set; }

    /// <summary>
    /// Personal or portfolio website URL.
    /// </summary>
    public string? Website { get; set; }

    /// <summary>
    /// LinkedIn profile URL.
    /// </summary>
    public string? LinkedIn { get; set; }

    /// <summary>
    /// Instagram profile handle or URL.
    /// </summary>
    public string? Instagram { get; set; }

    /// <summary>
    /// 24-digit numeric Iranian IBAN (Sheba) without the <c>IR</c> prefix, per domain validation rules.
    /// </summary>
    public string? ShebaNumber { get; set; }

    /// <summary>
    /// Numeric bank account number between 6 and 20 digits.
    /// </summary>
    public string? BankAccountNumber { get; set; }
}

/// <summary>
/// Seed schema representing a catalog <see cref="Category"/> node.
/// </summary>
public sealed class SeedCategoryModel
{
    /// <summary>
    /// Symbolic key used by child categories and courses.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Localized category title shown in navigation menus and filters.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Latin name stored alongside the localized title.
    /// </summary>
    public string LatinName { get; set; } = string.Empty;

    /// <summary>
    /// Relative sort order within the same parent branch.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Optional symbolic key of the parent category; null for root categories.
    /// </summary>
    public string? ParentKey { get; set; }

    /// <summary>
    /// Whether the category is active on the public catalog.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Seed schema representing a <see cref="Course"/> along with its category and instructor links.
/// </summary>
public sealed class SeedCourseModel
{
    /// <summary>
    /// Symbolic key referenced by sections, course FAQs, orders, favorites, and comments.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Primary Persian display title of the course.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// English or technical subtitle shown below the main title.
    /// </summary>
    public string LatinName { get; set; } = string.Empty;

    /// <summary>
    /// Short summary rendered on course listing cards.
    /// </summary>
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>
    /// Rich HTML course overview displayed on the course details page.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Unique lowercase ASCII URL slug matching domain slug rules.
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Base tuition price in Toman; null indicates a free course.
    /// </summary>
    public decimal? Price { get; set; }

    /// <summary>
    /// Discount calculation type applied when a sale is active.
    /// </summary>
    public DiscountType DiscountType { get; set; } = DiscountType.None;

    /// <summary>
    /// Percentage (0–100) or fixed Toman discount value depending on <see cref="DiscountType"/>.
    /// </summary>
    public decimal? DiscountValue { get; set; }

    /// <summary>
    /// Whether the course discount/sale flag is currently active.
    /// </summary>
    public bool IsSaleActive { get; set; }

    /// <summary>
    /// Visibility status controlling public listing exposure.
    /// </summary>
    public DisplayStatus DisplayStatus { get; set; } = DisplayStatus.Published;

    /// <summary>
    /// Whether the course appears in featured highlights.
    /// </summary>
    public bool IsFeatured { get; set; }

    /// <summary>
    /// Whether the course appears in special amazing deals.
    /// </summary>
    public bool IsAmazing { get; set; }

    /// <summary>
    /// Relative cover image path under <c>wwwroot/seeding/courses/</c> (e.g. <c>/seeding/courses/1.jpg</c>).
    /// </summary>
    public string? MainImage { get; set; }

    /// <summary>
    /// Symbolic keys of <see cref="SeedCategoryModel"/> entries assigned to this course.
    /// </summary>
    public List<string> CategoryKeys { get; set; } = [];

    /// <summary>
    /// Symbolic keys of <see cref="SeedInstructorProfileModel"/> entries teaching this course.
    /// </summary>
    public List<string> InstructorKeys { get; set; } = [];
}

/// <summary>
/// Seed schema representing a <see cref="CourseSection"/> within a course curriculum.
/// </summary>
public sealed class SeedCourseSectionModel
{
    /// <summary>
    /// Symbolic key referenced by episodes.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the owning course.
    /// </summary>
    public string CourseKey { get; set; } = string.Empty;

    /// <summary>
    /// Localized section heading.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Display order within the owning course.
    /// </summary>
    public int DisplayOrder { get; set; }
}

/// <summary>
/// Seed schema representing an <see cref="Episode"/> hosted externally on Aparat.
/// </summary>
public sealed class SeedEpisodeModel
{
    /// <summary>
    /// Symbolic key referenced by attachments and user watch progress rows.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the parent <see cref="SeedCourseSectionModel"/>.
    /// </summary>
    public string SectionKey { get; set; } = string.Empty;

    /// <summary>
    /// Localized lesson title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Concise lesson summary shown alongside the curriculum item.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Zero-based or positive ordering weight within the section.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Whether the episode can be streamed publicly without purchasing the course.
    /// </summary>
    public bool IsFree { get; set; }

    /// <summary>
    /// External public Aparat video URL (e.g. <c>https://www.aparat.com/v/jc26d</c>).
    /// </summary>
    public string VideoUrl { get; set; } = string.Empty;

    /// <summary>
    /// Exact video duration in whole seconds.
    /// </summary>
    public int DurationSeconds { get; set; }
}

/// <summary>
/// Seed schema representing a downloadable <see cref="EpisodeAttachment"/> metadata row.
/// </summary>
public sealed class SeedEpisodeAttachmentModel
{
    /// <summary>
    /// Symbolic key of the owning episode.
    /// </summary>
    public string EpisodeKey { get; set; } = string.Empty;

    /// <summary>
    /// Download display file name presented to students.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Valid protected storage key in the format <c>files/&lt;32-hex&gt;.&lt;ext&gt;</c>.
    /// </summary>
    public string StoragePath { get; set; } = string.Empty;

    /// <summary>
    /// MIME content type associated with the attachment.
    /// </summary>
    public string ContentType { get; set; } = "application/zip";

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long Size { get; set; }
}

/// <summary>
/// Seed schema representing a course-level <see cref="CourseFaq"/> entry.
/// </summary>
public sealed class SeedCourseFaqModel
{
    /// <summary>
    /// Symbolic key of the owning course.
    /// </summary>
    public string CourseKey { get; set; } = string.Empty;

    /// <summary>
    /// Question headline displayed on the course FAQ accordion.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Detailed answer text.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Display order within the course FAQ list.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Whether the question is active on the public course page.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Seed schema representing a <see cref="BlogCategory"/> node.
/// </summary>
public sealed class SeedBlogCategoryModel
{
    /// <summary>
    /// Symbolic key referenced by child blog categories and blog posts.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Localized category title.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Latin category name.
    /// </summary>
    public string LatinName { get; set; } = string.Empty;

    /// <summary>
    /// Unique lowercase ASCII URL slug.
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Ordering weight among sibling blog categories.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Optional symbolic key of the parent blog category; null for root categories.
    /// </summary>
    public string? ParentKey { get; set; }

    /// <summary>
    /// Whether the blog category is visible publicly.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Seed schema representing a public <see cref="BlogPost"/>.
/// </summary>
public sealed class SeedBlogPostModel
{
    /// <summary>
    /// Symbolic key referenced by blog comments.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Article title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Short excerpt shown on blog index and card views.
    /// </summary>
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>
    /// Full HTML body content of the article.
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the authoring user.
    /// </summary>
    public string AuthorKey { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the owning blog category.
    /// </summary>
    public string CategoryKey { get; set; } = string.Empty;

    /// <summary>
    /// Unique lowercase ASCII URL slug.
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Relative cover image path under <c>wwwroot/seeding/blogs/</c> (e.g. <c>/seeding/blogs/1.jpg</c>).
    /// </summary>
    public string? Image { get; set; }

    /// <summary>
    /// Display order in blog listings.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Public visibility status of the post.
    /// </summary>
    public DisplayStatus DisplayStatus { get; set; } = DisplayStatus.Published;
}

/// <summary>
/// Seed schema representing a global site <see cref="Faq"/> entry.
/// </summary>
public sealed class SeedFaqModel
{
    /// <summary>
    /// Question headline.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Complete answer description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Sort order shown in the public FAQ page.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Whether the entry is active publicly.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Seed schema representing a promotional <see cref="Coupon"/>.
/// </summary>
public sealed class SeedCouponModel
{
    /// <summary>
    /// Symbolic key referenced by discounted orders.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Coupon code string (normalized to uppercase on creation).
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Discount computation mode (percentage or fixed amount).
    /// </summary>
    public CouponType Type { get; set; }

    /// <summary>
    /// Percentage value (1–100) or fixed amount in Toman.
    /// </summary>
    public decimal Value { get; set; }

    /// <summary>
    /// Optional minimum subtotal required to apply this coupon.
    /// </summary>
    public decimal? MinOrderAmount { get; set; }

    /// <summary>
    /// Maximum redemptions allowed; null indicates unlimited usage.
    /// </summary>
    public int? UsageLimit { get; set; }

    /// <summary>
    /// Number of days relative to UTC now when the validity window starts.
    /// </summary>
    public int StartOffsetDays { get; set; }

    /// <summary>
    /// Number of days relative to UTC now when the validity window ends.
    /// </summary>
    public int EndOffsetDays { get; set; }

    /// <summary>
    /// Whether the coupon is active.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Seed schema representing a customer <see cref="Order"/> and its line items.
/// </summary>
public sealed class SeedOrderModel
{
    /// <summary>
    /// Symbolic key referenced by payments, invoices, and user course entitlements.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the purchasing user.
    /// </summary>
    public string UserKey { get; set; } = string.Empty;

    /// <summary>
    /// Optional symbolic key of the applied coupon.
    /// </summary>
    public string? CouponKey { get; set; }

    /// <summary>
    /// Total monetary amount deducted by the applied coupon.
    /// </summary>
    public decimal CouponDiscountAmount { get; set; }

    /// <summary>
    /// Days in the past relative to UTC now when the order was created and settled.
    /// </summary>
    public int CreatedDaysAgo { get; set; }

    /// <summary>
    /// Target lifecycle state for the order (e.g. <see cref="OrderStatus.Paid"/>).
    /// </summary>
    public OrderStatus Status { get; set; } = OrderStatus.Paid;

    /// <summary>
    /// Courses included in this order.
    /// </summary>
    public List<SeedOrderItemModel> Items { get; set; } = [];
}

/// <summary>
/// Seed schema representing a single line item within a <see cref="SeedOrderModel"/>.
/// </summary>
public sealed class SeedOrderItemModel
{
    /// <summary>
    /// Symbolic key of the purchased course.
    /// </summary>
    public string CourseKey { get; set; } = string.Empty;

    /// <summary>
    /// Effective unit price at checkout time (after course discount).
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Purchased seat count (typically 1 for a course entitlement).
    /// </summary>
    public int Quantity { get; set; } = 1;
}

/// <summary>
/// Seed schema representing a <see cref="Payment"/> transaction attempt.
/// </summary>
public sealed class SeedPaymentModel
{
    /// <summary>
    /// Symbolic key referenced by invoices.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the associated order.
    /// </summary>
    public string OrderKey { get; set; } = string.Empty;

    /// <summary>
    /// Payment gateway method used for settlement.
    /// </summary>
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.ZarinPal;

    /// <summary>
    /// Payable amount submitted to the gateway.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Unique gateway authority token.
    /// </summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>
    /// Unique gateway tracking reference code when settled.
    /// </summary>
    public string? TrackingNumber { get; set; }

    /// <summary>
    /// Terminal or current status of the payment record.
    /// </summary>
    public PaymentStatus Status { get; set; } = PaymentStatus.Successful;

    /// <summary>
    /// Days ago in UTC when the payment was confirmed.
    /// </summary>
    public int PaidDaysAgo { get; set; }
}

/// <summary>
/// Seed schema representing an issued purchase <see cref="Invoice"/> and its snapshot lines.
/// </summary>
public sealed class SeedInvoiceModel
{
    /// <summary>
    /// Unique human-readable invoice identifier (e.g. <c>INV-1404-1001</c>).
    /// </summary>
    public string InvoiceNumber { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the owning order.
    /// </summary>
    public string OrderKey { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the successful payment.
    /// </summary>
    public string PaymentKey { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the customer user.
    /// </summary>
    public string UserKey { get; set; } = string.Empty;

    /// <summary>
    /// Days ago in UTC when the invoice was issued.
    /// </summary>
    public int IssuedDaysAgo { get; set; }

    /// <summary>
    /// Snapshot of customer full name at issue time.
    /// </summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// Snapshot of customer phone number at issue time.
    /// </summary>
    public string CustomerPhone { get; set; } = string.Empty;

    /// <summary>
    /// Snapshot of customer e-mail at issue time.
    /// </summary>
    public string CustomerEmail { get; set; } = string.Empty;

    /// <summary>
    /// Snapshot coupon code applied, when any.
    /// </summary>
    public string? CouponCode { get; set; }

    /// <summary>
    /// Coupon discount snapshot amount.
    /// </summary>
    public decimal CouponDiscount { get; set; }

    /// <summary>
    /// Tax snapshot amount.
    /// </summary>
    public decimal Tax { get; set; }

    /// <summary>
    /// Frozen line items belonging to this invoice.
    /// </summary>
    public List<SeedInvoiceItemModel> Items { get; set; } = [];
}

/// <summary>
/// Seed schema representing one <see cref="InvoiceItem"/> line on an invoice.
/// </summary>
public sealed class SeedInvoiceItemModel
{
    /// <summary>
    /// Symbolic key of the invoiced course.
    /// </summary>
    public string CourseKey { get; set; } = string.Empty;

    /// <summary>
    /// Course title captured on the invoice at issue time.
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Number of units invoiced.
    /// </summary>
    public int Quantity { get; set; } = 1;

    /// <summary>
    /// Effective unit price snapshot.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Line-level discount snapshot.
    /// </summary>
    public decimal Discount { get; set; }
}

/// <summary>
/// Seed schema representing a <see cref="UserCourse"/> ownership grant.
/// </summary>
public sealed class SeedUserCourseModel
{
    /// <summary>
    /// Symbolic key of the student user.
    /// </summary>
    public string UserKey { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the owned course.
    /// </summary>
    public string CourseKey { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the settled order that granted access.
    /// </summary>
    public string OrderKey { get; set; } = string.Empty;

    /// <summary>
    /// Days ago in UTC when enrollment was granted.
    /// </summary>
    public int PurchasedDaysAgo { get; set; }
}

/// <summary>
/// Seed schema representing a <see cref="UserEpisodeProgress"/> playback checkpoint.
/// </summary>
public sealed class SeedUserEpisodeProgressModel
{
    /// <summary>
    /// Symbolic key of the watching user.
    /// </summary>
    public string UserKey { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the watched episode.
    /// </summary>
    public string EpisodeKey { get; set; } = string.Empty;

    /// <summary>
    /// Days ago in UTC when the user first/last watched the episode.
    /// </summary>
    public int WatchedDaysAgo { get; set; }

    /// <summary>
    /// Last recorded playback offset in seconds.
    /// </summary>
    public int PositionSeconds { get; set; }

    /// <summary>
    /// Whether the episode reached completion (<see cref="EpisodeWatchStatus.Watched"/>) or remains in progress.
    /// </summary>
    public bool IsCompleted { get; set; }
}

/// <summary>
/// Seed schema representing a <see cref="FavoriteCourse"/> wishlist entry.
/// </summary>
public sealed class SeedFavoriteCourseModel
{
    /// <summary>
    /// Symbolic key of the user who saved the course.
    /// </summary>
    public string UserKey { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the favorited course.
    /// </summary>
    public string CourseKey { get; set; } = string.Empty;
}

/// <summary>
/// Seed schema representing a <see cref="Comment"/> on either a course or a blog post.
/// </summary>
public sealed class SeedCommentModel
{
    /// <summary>
    /// Symbolic key allowing child replies to reference a parent comment.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Symbolic key of the authoring user.
    /// </summary>
    public string AuthorKey { get; set; } = string.Empty;

    /// <summary>
    /// Target course symbolic key; mutually exclusive with <see cref="BlogPostKey"/>.
    /// </summary>
    public string? CourseKey { get; set; }

    /// <summary>
    /// Target blog post symbolic key; mutually exclusive with <see cref="CourseKey"/>.
    /// </summary>
    public string? BlogPostKey { get; set; }

    /// <summary>
    /// Optional symbolic key of the parent comment when this record is a reply.
    /// </summary>
    public string? ParentKey { get; set; }

    /// <summary>
    /// Comment message body in Persian.
    /// </summary>
    public string Body { get; set; } = string.Empty;
}

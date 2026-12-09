# وایلند — موجودیت‌ها و مدل پایگاه‌داده

> مدل persistence همان‌طور که `WhylandDbContext` و کلاس‌های `Persistence/Configurations` map می‌کنند. PostgreSQL؛ مایگریشن `20261201114825_Init` همه جدول‌های زیر را می‌سازد.

<!-- toc:start -->
## فهرست مطالب

- [۱. قراردادهای این جدول‌ها](#sec-1)
- [۲. نقشه schema](#sec-2)
- [۳. هویت](#sec-3)
  - [۳.۱ User — `identity.Users`](#sec-4)
  - [۳.۲ UserProfile — `identity.UserProfiles`](#sec-5)
  - [۳.۳ InstructorProfile — `identity.InstructorProfiles`](#sec-6)
  - [۳.۴ ExternalLogin — `identity.ExternalLogins`](#sec-7)
  - [۳.۵ OtpRequest — `identity.OtpRequests`](#sec-8)
  - [۳.۶ Role — `identity.Roles`](#sec-9)
  - [۳.۷ Permission — `identity.Permissions`](#sec-10)
  - [۳.۸ UserRole — `identity.UserRoles`](#sec-11)
  - [۳.۹ RolePermission — `identity.RolePermissions`](#sec-12)
- [۴. کاتالوگ](#sec-13)
  - [۴.۱ Category — `catalog.Categories`](#sec-14)
  - [۴.۲ Course — `catalog.Courses`](#sec-15)
  - [۴.۳ CourseCategory — `catalog.CourseCategories`](#sec-16)
  - [۴.۴ CourseInstructor — `catalog.CourseInstructors`](#sec-17)
  - [۴.۵ CourseSection — `catalog.CourseSections`](#sec-18)
  - [۴.۶ Episode — `catalog.Episodes`](#sec-19)
  - [۴.۷ EpisodeAttachment — `catalog.EpisodeAttachments`](#sec-20)
  - [۴.۸ CourseFaq — `catalog.CourseFaqs`](#sec-21)
- [۵. فروش](#sec-22)
  - [۵.۱ Coupon — `commerce.Coupons`](#sec-23)
  - [۵.۲ Order — `commerce.Orders`](#sec-24)
  - [۵.۳ OrderItem — `commerce.OrderItems`](#sec-25)
  - [۵.۴ Payment — `commerce.Payments`](#sec-26)
  - [۵.۵ Invoice — `commerce.Invoices`](#sec-27)
  - [۵.۶ InvoiceItem — `commerce.InvoiceItems`](#sec-28)
- [۶. یادگیری](#sec-29)
  - [۶.۱ UserCourse — `learning.UserCourses`](#sec-30)
  - [۶.۲ UserEpisodeProgress — `learning.UserEpisodeProgresses`](#sec-31)
- [۷. وبلاگ](#sec-32)
  - [۷.۱ BlogCategory — `blog.BlogCategories`](#sec-33)
  - [۷.۲ BlogPost — `blog.BlogPosts`](#sec-34)
- [۸. تعامل](#sec-35)
  - [۸.۱ Comment — `interactions.Comments`](#sec-36)
  - [۸.۲ FavoriteCourse — `interactions.FavoriteCourses`](#sec-37)
- [۹. تنظیمات](#sec-38)
  - [۹.۱ SiteSetting — `settings.SiteSettings`](#sec-39)
- [۱۰. محتوا](#sec-40)
  - [۱۰.۱ Faq — `content.Faqs`](#sec-41)
- [۱۱. پشتیبانی](#sec-45)
  - [۱۱.۱ TicketDepartment — `support.TicketDepartments`](#sec-46)
  - [۱۱.۲ TicketTopic — `support.TicketTopics`](#sec-47)
  - [۱۱.۳ Ticket — `support.Tickets`](#sec-48)
  - [۱۱.۴ TicketMessage — `support.TicketMessages`](#sec-49)
  - [۱۱.۵ TicketAttachment — `support.TicketAttachments`](#sec-50)
- [۱۲. Enumها](#sec-42)
- [۱۳. خلاصه روابط](#sec-43)
- [۱۴. نکات mapping و کوئری](#sec-44)

---

<!-- toc:end -->

<a id="sec-1"></a>

## ۱. قراردادهای این جدول‌ها

| قرارداد | معنا |
|---|---|
| `فیلد` | نام property عمومی روی موجودیت دامنه. |
| `نوع` | نوع CLR/دامنه. شناسه‌ها wrapper strongly typed (`UserId`، `CourseId`، …) روی `Guid` یا `long` هستند. |
| `محدودیت` | طول، الزامی/اختیاری، یکتایی، کلید خارجی و قواعد کلید که دامنه یا mapping EF اعمال می‌کند. |
| `نکته` | رفتار، پیش‌فرض و نحوه استفاده. |

قواعدی که به همه جدول‌ها اعمال می‌شود:

1. **فیلدهای audit** — هر موجودیت مشتق از `BaseEntity<TId>` (۲۸ موجودیت از ۳۶) چهار فیلد `CreatedAt DateTime`، `CreatedBy UserId?`، `UpdatedAt DateTime?` و `UpdatedBy UserId?` دارد. `AuditableEntityInterceptor` آن‌ها را درست قبل از ذخیره می‌نویسد و هر جدول هر چهار فیلد را در ردیف جداگانه آورده است. نوع ستون‌ها: `timestamp with time zone` (الزامی برای `CreatedAt`، nullable برای `UpdatedAt`) و `uuid` nullable برای دو ارجاع کاربر.
2. **فیلدهای حذف نرم** — `IsDeleted bool`، `DeletedAt DateTime?` و `DeletedBy UserId?` فقط روی نوع‌های `ISoftDeletable` (۱۹ موجودیت: Role، Permission، Category، Course، CourseSection، Episode، EpisodeAttachment، CourseFaq، Coupon، Order، Invoice، BlogCategory، BlogPost، Comment، SiteSetting، Faq، TicketDepartment، TicketTopic، Ticket). `OnModelCreating` فیلتر global `IsDeleted = false` را اعمال می‌کند و هر یک از این جدول‌ها هر سه ردیف را دارد.
3. **ردیف‌های بدون مجموعه کامل audit** — `ExternalLogin`، `UserRole`، `RolePermission`، `UserCourse` و `FavoriteCourse` فقط `CreatedAt` اختصاصی دارند؛ `UserEpisodeProgress` همان `CreatedAt`/`UpdatedAt` خودش را نگه می‌دارد؛ `CourseCategory` و `CourseInstructor` فقط دو ستون کلید را دارند. هیچ‌کدام نه auditable هستند نه soft-deletable.
4. زمان‌ها UTC، پول `decimal` به تومان و کلید خارجی nullable یعنی «رابطه اختیاری».

<a id="sec-2"></a>

## ۲. نقشه schema

| Schema | جدول‌ها |
|---|---|
| `identity` | Users، UserProfiles، InstructorProfiles، ExternalLogins، OtpRequests، Roles، Permissions، UserRoles، RolePermissions |
| `catalog` | Categories، Courses، CourseCategories، CourseInstructors، CourseSections، Episodes، EpisodeAttachments، CourseFaqs |
| `commerce` | Orders، OrderItems، Payments، Invoices، InvoiceItems، Coupons |
| `learning` | UserCourses، UserEpisodeProgresses |
| `blog` | BlogCategories، BlogPosts |
| `interactions` | Comments، FavoriteCourses |
| `settings` | SiteSettings |
| `content` | Faqs |
| `support` | TicketDepartments، TicketTopics، Tickets، TicketMessages، TicketAttachments |

<a id="sec-3"></a>

## ۳. هویت

<a id="sec-4"></a>

### ۳.۱ User — `identity.Users`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `UserId` (Guid) | PK؛ هنگام ساخت تولید می‌شود | روی wire یک scalar |
| `FirstName` | `string` | الزامی، ≤۱۰۰ | نام نمایشی؛ در فیلتر پنل و فاکتور |
| `LastName` | `string` | ≤۱۰۰، می‌تواند خالی باشد | ارائه‌دهنده ممکن است نام خانوادگی ندهد |
| `PhoneNumber` | `string?` | ≤۲۰؛ در صورت وجود یکتا؛ قبل از ذخیره نرمال | شناسه ورود با رمز و هدف اتصال OTP |
| `Email` | `string?` | ≤۲۵۶؛ در صورت وجود یکتا؛ بدون حساسیت به حروف | کلید اتصال گوگل وقتی تأییدشده باشد |
| `PasswordHash` | `string?` | ≤۵۱۲؛ BCrypt | برای حساب فقط-OTP/گوگل تهی |
| `IsActive` | `bool` | پیش‌فرض true | حساب غیرفعال نمی‌تواند وارد شود |
| `LastLoginAt` | `DateTime?` | UTC | با `RecordSuccessfulLogin` ست می‌شود |
| `FailedLoginAttempts` | `int` | ≥۰ | با هر رمز غلط زیاد می‌شود |
| `LockoutUntilUtc` | `DateTime?` | UTC | بعد از `Auth:PasswordMaxFailedAttempts` (۵) به مدت `PasswordLockoutMinutes` (۱۵) |
| `Profile` | `UserProfile?` | ۱:۱ | ردیف پروفایل اختیاری |
| `InstructorProfile` | `InstructorProfile?` | ۱:۱ | فقط برای مدرسان |
| `UserRoles` | `ICollection<UserRole>` | ۱:n | تخصیص نقش‌ها |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-5"></a>

### ۳.۲ UserProfile — `identity.UserProfiles`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `UserId` | `UserId` (Guid) | PK + FK → Users؛ یک ردیف برای هر کاربر | کلید اصلی مشترک |
| `User` | `User` | nav الزامی | — |
| `BirthDate` | `DateOnly?` | نه در آینده | ورود/نمایش شمسی |
| `Gender` | `Gender?` | `Male`/`Female` | اختیاری |
| `Avatar` | `string?` | ≤۲۵۶؛ مسیر نسبی | از root تصاویر سرو می‌شود |
| `AvatarIsUserChoice` | `bool` | پیش‌فرض false | بعد از آپلود یا حذف توسط مالک true می‌شود و از بازنویسی توسط ارائه‌دهنده جلوگیری می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. حذف نرم ندارد |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-6"></a>

### ۳.۳ InstructorProfile — `identity.InstructorProfiles`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `UserId` | `UserId` (Guid) | PK + FK → Users، یکتا | یک پروفایل برای هر مدرس |
| `User` | `User` | nav الزامی | — |
| `ProfileImage` | `string?` | ≤۲۵۶ | مسیر تصویر نسبی |
| `Bio` | `string?` | ≤۱۰۰۰ | متن کوتاه کارت |
| `Biography` | `string?` | ≤۴۰۰۰ | متن بلند صفحه |
| `Specialization` | `string?` | ≤۲۰۰ | متن آزاد |
| `Website` | `string?` | ≤۲۵۶ | لینک آزاد |
| `LinkedIn` | `string?` | ≤۲۵۶ | لینک آزاد |
| `Instagram` | `string?` | ≤۲۵۶ | لینک آزاد |
| `ShebaNumber` | `string?` | ≤۲۶؛ ۲۴ رقم، بدون پیشوند `IR` | فقط پروفایل؛ فرایند تسویه وجود ندارد |
| `BankAccountNumber` | `string?` | ≤۲۶؛ ۶ تا ۲۰ رقم | فقط پروفایل |
| `CourseInstructors` | `ICollection<CourseInstructor>` | ۱:n | دوره‌های تدریس‌شده |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. حذف نرم ندارد |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-7"></a>

### ۳.۴ ExternalLogin — `identity.ExternalLogins`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `ExternalLoginId` (Guid) | PK | — |
| `UserId` | `UserId` (Guid) | FK → Users، الزامی | کاربر می‌تواند چند ارائه‌دهنده داشته باشد |
| `Provider` | `string` | الزامی، ≤۱۰۰، یکتا با `ProviderKey` | مثلاً `Google` |
| `ProviderKey` | `string` | الزامی، ≤۲۵۶، یکتا با `Provider` | subject ارائه‌دهنده |
| `CreatedAt` | `DateTime` | UTC | تنها timestamp؛ از `BaseEntity` نیست |
| `User` | `User` | nav الزامی | — |

<a id="sec-8"></a>

### ۳.۵ OtpRequest — `identity.OtpRequests`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `OtpRequestId` (Guid) | PK | — |
| `PhoneNumber` | `string` | الزامی، ≤۲۰، نرمال‌شده | شماره هدف |
| `CodeHash` | `string` | الزامی، ≤۲۵۶ | فقط هش؛ متن خام ذخیره نمی‌شود |
| `AttemptCount` | `int` | ≥۰ | با هر کد غلط زیاد می‌شود |
| `MaxAttempts` | `int` | >۰ | هنگام صدور از `Auth:OtpMaxAttempts` (۵) کپی می‌شود |
| `ExpiresAt` | `DateTime` | UTC، الزامی | `Auth:OtpExpiryMinutes` (۲) بعد از صدور |
| `IsUsed` | `bool` | پیش‌فرض false | یک‌بارمصرف |
| `Purpose` | `OtpPurpose` | `Login`، `PasswordReset`، `PhoneBinding` | کد فقط برای هدف خودش کار می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. حذف نرم ندارد |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-9"></a>

### ۳.۶ Role — `identity.Roles`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `RoleId` (long) | PK، identity | — |
| `Name` | `string` | الزامی، ≤۱۰۰، یکتا | نام ماشینی (`SuperAdmin`، `Admin`، `Instructor`، `User`) |
| `Title` | `string` | الزامی، ≤۱۰۰ | عنوان فارسی |
| `IsSystem` | `bool` | پیش‌فرض false | نقش سیستمی تغییر نام/حذف نمی‌شود |
| `UserRoles` | `ICollection<UserRole>` | ۱:n | تخصیص‌ها |
| `RolePermissions` | `ICollection<RolePermission>` | ۱:n | مجوزها |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. `MarkDeleted` / `Restore` |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-10"></a>

### ۳.۷ Permission — `identity.Permissions`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `PermissionId` (long) | PK، identity | — |
| `Name` | `string` | الزامی، ≤۱۰۰ | برچسب فارسی |
| `Key` | `string` | الزامی، ≤۱۰۰، یکتا | کلید ثابت همه policyها، مثل `course.edit` |
| `IsSystem` | `bool` | پیش‌فرض false | مجوز سیستمی سید می‌شود، در پنل ساخته نمی‌شود |
| `RolePermissions` | `ICollection<RolePermission>` | ۱:n | مجوزها |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. از کوئری عادی پنهان |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-11"></a>

### ۳.۸ UserRole — `identity.UserRoles`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `UserId` | `UserId` | بخش PK، FK → Users | کلید ترکیبی با `RoleId` |
| `RoleId` | `RoleId` | بخش PK، FK → Roles | تخصیص تکراری ممکن نیست |
| `CreatedAt` | `DateTime` | UTC | هنگام درج |
| `User` / `Role` | nav | الزامی | — |

<a id="sec-12"></a>

### ۳.۹ RolePermission — `identity.RolePermissions`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `RoleId` | `RoleId` | بخش PK، FK → Roles | کلید ترکیبی با `PermissionId` |
| `PermissionId` | `PermissionId` | بخش PK، FK → Permissions | — |
| `CreatedAt` | `DateTime` | UTC | هنگام درج |
| `Role` / `Permission` | nav | الزامی | — |

<a id="sec-13"></a>

## ۴. کاتالوگ

<a id="sec-14"></a>

### ۴.۱ Category — `catalog.Categories`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `CategoryId` (long) | PK، identity | — |
| `Name` | `string` | الزامی، ≤۲۰۰ | نام فارسی |
| `LatinName` | `string` | الزامی، ≤۲۰۰ | در فیلتر/URL |
| `DisplayOrder` | `int` | ≥۰ | ترتیب داخل والد |
| `ParentId` | `CategoryId?` | FK → Categories؛ تهی = ریشه | عمق ≤۳ و ≤۳ فرزند برای هر والد |
| `IsActive` | `bool` | پیش‌فرض true | شاخه غیرفعال از فیلتر عمومی حذف می‌شود |
| `Parent` / `Children` | nav | رابطه self | — |
| `CourseCategories` | `ICollection<CourseCategory>` | ۱:n | دوره‌های این دسته |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. `MarkDeleted` / `Restore` |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-15"></a>

### ۴.۲ Course — `catalog.Courses`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `CourseId` (long) | PK، identity | در سبد، سفارش و مسیر مدیا |
| `Name` | `string` | الزامی، ≤۲۰۰ | — |
| `LatinName` | `string` | الزامی، ≤۲۰۰ | — |
| `ShortDescription` | `string` | الزامی، ≤۵۰۰ | متن کارت/لیست |
| `Description` | `string?` | HTML؛ هنگام نوشتن پاک‌سازی | بدنه صفحه دوره |
| `Slug` | `string` | الزامی، ≤۳۰۰، یکتا؛ `[a-z0-9]+(-[a-z0-9]+)*` | کلید URL عمومی |
| `MainImage` | `string?` | ≤۵۱۲ | مسیر نسبی زیر root تصاویر |
| `Price` | `decimal?` | تهی = رایگان؛ پولی باید > ۰ | تومان |
| `DiscountType` | `DiscountType` | `None`، `Percentage`، `FixedAmount` | — |
| `DiscountValue` | `decimal?` | درصد ۰–۱۰۰؛ ثابت ≤ قیمت؛ وقتی تخفیف فعال است الزامی | — |
| `IsSaleActive` | `bool` | پیش‌فرض true | کلید خرید، مستقل از قیمت |
| `DisplayStatus` | `DisplayStatus` | `Draft`، `Published`، `Hidden` | فقط `Published` عمومی است |
| `IsFeatured` | `bool` | — | بلوک «ویژه» خانه |
| `IsAmazing` | `bool` | — | بلوک «شگفت‌انگیز» خانه |
| `CourseCategories` / `CourseInstructors` | مجموعه | جایگزینی کامل | `ReplaceCategories` / `ReplaceInstructors` |
| `Sections` / `CourseFaqs` | مجموعه | ۱:n | سرفصل و پرسش‌ها |
| مقادیر مشتق | `IsFree`، `IsPaid`، `GetEffectivePrice()` | محاسبه‌شده | ذخیره نمی‌شوند |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-16"></a>

### ۴.۳ CourseCategory — `catalog.CourseCategories`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `CourseId` | `CourseId` | بخش PK، FK → Courses | کلید ترکیبی |
| `CategoryId` | `CategoryId` | بخش PK، FK → Categories | جفت یکتا |
| `Course` / `Category` | nav | الزامی | — |

<a id="sec-17"></a>

### ۴.۴ CourseInstructor — `catalog.CourseInstructors`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `CourseId` | `CourseId` | بخش PK، FK → Courses | کلید ترکیبی |
| `InstructorProfileId` | `InstructorProfileId` | بخش PK، FK → InstructorProfiles | جفت یکتا |
| `Course` / `InstructorProfile` | nav | الزامی | — |

<a id="sec-18"></a>

### ۴.۵ CourseSection — `catalog.CourseSections`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `CourseSectionId` (long) | PK، identity | — |
| `CourseId` | `CourseId` | FK → Courses، الزامی | — |
| `Course` | `Course` | nav الزامی | — |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `DisplayOrder` | `int` | ≥۰ | هندلر reorder بازنویسی می‌کند |
| `Episodes` | `ICollection<Episode>` | ۱:n | — |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-19"></a>

### ۴.۶ Episode — `catalog.Episodes`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `EpisodeId` (long) | PK، identity | در مسیر مدیا/پیشرفت |
| `SectionId` | `CourseSectionId` | FK → CourseSections، الزامی | — |
| `Section` | `CourseSection` | nav الزامی | — |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `Description` | `string?` | ≤۲۰۰۰ | متن اختیاری درس |
| `Video` | `string?` | مجموع ≤۱۰۲۴؛ کلید storage ≤۵۱۲ یا URL مطلق http(s) | URL خارجی redirect، فایل ذخیره‌شده استریم |
| `Duration` | `TimeSpan?` | وقتی ویدیو هست >۰ و ≤۲۴h | از متادیتای MP4 آپلودی هم خوانده می‌شود |
| `IsFree` | `bool` | پیش‌فرض false | پیش‌نمایش رایگان بدون خرید |
| `DisplayOrder` | `int` | ≥۰ | ترتیب داخل سرفصل |
| `Attachments` | `ICollection<EpisodeAttachment>` | ۱:n | فایل‌های محافظت‌شده |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-20"></a>

### ۴.۷ EpisodeAttachment — `catalog.EpisodeAttachments`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `EpisodeAttachmentId` (long) | PK، identity | — |
| `EpisodeId` | `EpisodeId` | FK → Episodes، الزامی | حداکثر ۱۰ پیوست در هر اپیزود (سیاست آپلود) |
| `Episode` | `Episode` | nav الزامی | — |
| `FileName` | `string` | الزامی، ≤۲۵۶ | نام نمایشی اصلی |
| `StoragePath` | `string` | الزامی، ≤۵۱۲ | کلید storage محافظت‌شده، هرگز URL عمومی |
| `ContentType` | `string` | الزامی، ≤۱۲۸ | از بررسی allowlist |
| `Size` | `long` | >۰ | بایت؛ سقف ۱۰۰MB هر فایل |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. purge فایل ذخیره‌شده را پاک می‌کند |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-21"></a>

### ۴.۸ CourseFaq — `catalog.CourseFaqs`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `CourseFaqId` (long) | PK، identity | — |
| `CourseId` | `CourseId` | FK → Courses، الزامی | — |
| `Course` | `Course` | nav الزامی | — |
| `Title` | `string` | الزامی، ≤۲۰۰ | پرسش |
| `Description` | `string` | الزامی، ≤۲۰۰۰ | پاسخ |
| `DisplayOrder` | `int` | ≥۰ | — |
| `IsActive` | `bool` | پیش‌فرض true | در false پنهان |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-22"></a>

## ۵. فروش

<a id="sec-23"></a>

### ۵.۱ Coupon — `commerce.Coupons`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `CouponId` (Guid) | PK | — |
| `Code` | `string` | الزامی، ≤۵۰، یکتا، نرمال‌شده uppercase | کلید ورودی مشتری |
| `Type` | `CouponType` | `Percentage`، `FixedAmount` | — |
| `Value` | `decimal` | >۰؛ درصد ≤۱۰۰ | — |
| `MinOrderAmount` | `decimal?` | ≥۰ | حداقل subtotal |
| `UsageLimit` | `int?` | در صورت وجود >۰ | سقف کل مصرف |
| `UsedCount` | `int` | ≥۰، ≤ `UsageLimit` | با update شرطی SQL اتمیک رزرو می‌شود |
| `StartDate` / `EndDate` | `DateTime` | UTC؛ شروع < پایان | پنجره اعتبار |
| `IsActive` | `bool` | پیش‌فرض true | کلید دستی |
| `Orders` | `ICollection<Order>` | ۱:n | سفارش‌های استفاده‌کننده |
| مشتق | `CalculateDiscount`، `HasUsageLeft`، `IsApplicableAt` | محاسبه‌شده | — |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-24"></a>

### ۵.۲ Order — `commerce.Orders`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `OrderId` (Guid) | PK | در URL نتیجه/callback |
| `UserId` | `UserId` | FK → Users، الزامی | مالک |
| `TotalAmount` | `decimal` | ≥۰ | مبلغ نهایی فریزشده |
| `Status` | `OrderStatus` | `Pending`، `Paid`، `Cancelled`، `Failed` | گذارها در repository اتمیک |
| `PaidAt` | `DateTime?` | UTC | با `MarkPaid` |
| `ExpiresAt` | `DateTime?` | UTC | `Payment:PendingOrderExpirationMinutes` (۳۰) بعد از ساخت |
| `CouponId` | `CouponId?` | FK → Coupons | بدون کوپن تهی |
| `CouponDiscountAmount` | `decimal` | ≥۰ | تخفیف فریزشده |
| `User` / `Coupon` | nav | الزامی/اختیاری | — |
| `OrderItems` / `Payments` | مجموعه | ۱:n | خطوط و تلاش‌ها |
| رفتار | `IsPayable(now)`، `IsExpired(now)`، `CancelIfExpired`، `MarkPaid`، `MarkFailed`، `Cancel` | — | فقط سفارش `Pending` تغییر وضعیت می‌دهد |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. لیست پنل ردیف حذف‌شده را پنهان می‌کند |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-25"></a>

### ۵.۳ OrderItem — `commerce.OrderItems`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `OrderItemId` (long) | PK، identity | — |
| `OrderId` | `OrderId` | FK → Orders، الزامی | — |
| `CourseId` | `CourseId` | FK → Courses، الزامی | — |
| `Quantity` | `int` | ≥۱؛ برای دوره همیشه ۱ | سبد یک صندلی برای هر دوره می‌دهد |
| `UnitPrice` | `decimal` | ≥۰ | قیمت مؤثر فریزشده در checkout |
| `TotalPrice` | `decimal` | ≥۰ | `UnitPrice × Quantity` |
| `Order` / `Course` | nav | الزامی | — |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-26"></a>

### ۵.۴ Payment — `commerce.Payments`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `PaymentId` (Guid) | PK | — |
| `OrderId` | `OrderId` | FK → Orders، الزامی | — |
| `PaymentMethod` | `PaymentMethod` | `BankGateway`، `ZarinPal`، `SnappPay` | روش انتخابی نهایی است؛ callback باید با درگاه همان روش بخواند |
| `Amount` | `decimal` | ≥۰ | کپی مبلغ سفارش |
| `Status` | `PaymentStatus` | `Pending`، `Successful`، `Failed`، `Cancelled` | — |
| `Authority` | `string?` | ≤۱۰۰؛ در صورت وجود ایندکس یکتا | دستگیره ارائه‌دهنده؛ شبیه‌ساز `SIM…` |
| `TrackingNumber` | `string?` | ≤۱۰۰؛ در صورت وجود ایندکس یکتا | reference ارائه‌دهنده در موفقیت |
| `PaidAt` | `DateTime?` | UTC | با `MarkSuccessful` |
| `Order` | `Order` | nav الزامی | — |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. حذف نرم ندارد |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-27"></a>

### ۵.۵ Invoice — `commerce.Invoices`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `InvoiceId` (Guid) | PK | شناسه مسیر PDF/detail پروفایل |
| `InvoiceNumber` | `string` | الزامی، ≤۵۰، یکتا | `WL-yyyyMMdd-<12 hex>` |
| `InvoiceDate` | `DateTime` | UTC | زمان صدور |
| `OrderId` | `OrderId` | FK → Orders، ایندکس‌شده | منطق اپلیکیشن یک فاکتور برای هر سفارش صادر می‌کند؛ قید یکتای DB ندارد |
| `PaymentId` | `PaymentId` | FK → Payments | پرداخت تسویه‌کننده |
| `UserId` | `UserId` | FK → Users | مالک؛ در هر خواندن بررسی می‌شود |
| `CustomerName` | `string` | الزامی، ≤۲۰۰ | snapshot |
| `CustomerPhone` | `string` | الزامی، ≤۲۰ | snapshot |
| `CustomerEmail` | `string` | الزامی، ≤۲۵۶ | snapshot |
| `Subtotal` / `Discount` | `decimal` | ≥۰ | snapshot |
| `CouponCode` | `string?` | ≤۵۰ | snapshot کد استفاده‌شده |
| `CouponDiscount` | `decimal` | ≥۰ | snapshot |
| `Tax` | `decimal` | فعلاً همیشه ۰ | snapshot |
| `FinalAmount` | `decimal` | ≥۰ | snapshot |
| `PaymentStatus` | `PaymentStatus` | — | snapshot وضعیت پرداخت هنگام صدور |
| `Items` | مجموعه owned `InvoiceLine` | ۱:n | به InvoiceItems materialize می‌شود |
| `Order` / `User` | nav | الزامی | — |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. پنل ردیف حذف‌شده را پنهان می‌کند |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-28"></a>

### ۵.۶ InvoiceItem — `commerce.InvoiceItems`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `InvoiceItemId` (Guid) | PK | — |
| `InvoiceId` | `InvoiceId` | FK → Invoices، الزامی | — |
| `CourseId` | `CourseId` | FK → Courses | بدون navigation؛ فقط snapshot |
| `ProductName` | `string` | الزامی، ≤۲۰۰ | نام دوره در زمان صدور |
| `Quantity` | `int` | ≥۱ | — |
| `UnitPrice` / `Discount` / `TotalPrice` | `decimal` | ≥۰ | مقادیر فریزشده |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-29"></a>

## ۶. یادگیری

<a id="sec-30"></a>

### ۶.۱ UserCourse — `learning.UserCourses`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `UserId` | `UserId` | بخش PK، FK → Users | کلید ترکیبی با `CourseId` |
| `CourseId` | `CourseId` | بخش PK، FK → Courses | جفت ثبت یکتا |
| `OrderId` | `OrderId` | FK → Orders، الزامی | سفارش اعطاکننده دسترسی |
| `PurchasedAt` | `DateTime` | UTC | زمان اعطا |
| `User` / `Course` / `Order` | nav | الزامی | — |

<a id="sec-31"></a>

### ۶.۲ UserEpisodeProgress — `learning.UserEpisodeProgresses`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `UserId` | `UserId` | بخش PK، FK → Users | کلید ترکیبی با `EpisodeId` |
| `EpisodeId` | `EpisodeId` | بخش PK، FK → Episodes | — |
| `Status` | `EpisodeWatchStatus` | `NotWatched`، `InProgress`، `Watched`، `Locked` | `Locked` مدل شده اما قاعده gating آن را اعمال نمی‌کند |
| `LastWatchedPosition` | `TimeSpan?` | ۰…۲۴h (پخش‌کننده تا ۸۶۴۰۰s محدود می‌کند) | نقطه ادامه |
| `FirstWatchedAt` | `DateTime?` | UTC | اولین پخش ثبت‌شده |
| `CompletedAt` | `DateTime?` | UTC | با `Complete` |
| `LastWatchedAt` | `DateTime?` | UTC | با `Touch` |
| `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC | timestamp اختصاصی، نه مجموعه کامل audit |
| `User` / `Episode` | nav | الزامی | — |

<a id="sec-32"></a>

## ۷. وبلاگ

<a id="sec-33"></a>

### ۷.۱ BlogCategory — `blog.BlogCategories`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `BlogCategoryId` (long) | PK، identity | — |
| `Name` | `string` | الزامی، ≤۲۰۰ | — |
| `LatinName` | `string` | الزامی، ≤۲۰۰ | — |
| `Slug` | `string` | الزامی، ≤۳۰۰، یکتا | کلید فیلتر عمومی |
| `DisplayOrder` | `int` | ≥۰ | — |
| `ParentId` | `BlogCategoryId?` | FK → self؛ تهی = ریشه | درختی مثل دسته‌های کاتالوگ |
| `IsActive` | `bool` | پیش‌فرض true | — |
| `Parent` / `Children` / `BlogPosts` | nav | — | — |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-34"></a>

### ۷.۲ BlogPost — `blog.BlogPosts`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `BlogPostId` (long) | PK، identity | هدف دیدگاه |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `ShortDescription` | `string` | الزامی، ≤۵۰۰ | متن لیست/کارت |
| `Content` | `string` | HTML الزامی؛ هنگام نوشتن پاک‌سازی | بدنه مقاله |
| `AuthorId` | `UserId` | FK → Users، الزامی | — |
| `CategoryId` | `BlogCategoryId` | FK → BlogCategories، الزامی | — |
| `Image` | `string?` | ≤۵۱۲ | مسیر نسبی |
| `DisplayOrder` | `int` | ≥۰ | — |
| `DisplayStatus` | `DisplayStatus` | `Draft`، `Published`، `Hidden` | فقط Published عمومی است |
| `Slug` | `string` | الزامی، ≤۳۰۰، یکتا | کلید URL عمومی |
| `Author` / `Category` | nav | الزامی | — |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-35"></a>

## ۸. تعامل

<a id="sec-36"></a>

### ۸.۱ Comment — `interactions.Comments`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `CommentId` (long) | PK، identity | — |
| `Body` | `string` | الزامی، ≤۱۰۰۰ | متن ساده، پاک‌سازی‌شده |
| `CourseId` | `CourseId?` | FK → Courses؛ دقیقاً یک هدف | — |
| `BlogPostId` | `BlogPostId?` | FK → BlogPosts؛ دقیقاً یک هدف | دامنه یکی از دو را الزام می‌کند |
| `ParentId` | `CommentId?` | FK → Comments؛ همان هدف والد | تهی = دیدگاه اصلی |
| `AuthorId` | `UserId` | FK → Users، الزامی | از کوکی گرفته می‌شود |
| `Course` / `BlogPost` / `Parent` / `Author` | nav | اختیاری/الزامی | — |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. در سایت عمومی فقط نویسنده حذف می‌کند |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-37"></a>

### ۸.۲ FavoriteCourse — `interactions.FavoriteCourses`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `UserId` | `UserId` | بخش PK، FK → Users | کلید ترکیبی |
| `CourseId` | `CourseId` | بخش PK، FK → Courses | جفت علاقه‌مندی یکتا |
| `CreatedAt` | `DateTime` | UTC | — |
| `User` / `Course` | nav | الزامی | — |

<a id="sec-38"></a>

## ۹. تنظیمات

<a id="sec-39"></a>

### ۹.۱ SiteSetting — `settings.SiteSettings`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `SiteSettingId` (long) | PK، identity | — |
| `Key` | `string` | الزامی، ≤۲۰۰، یکتا | مثلاً `Home.HeroTitle` |
| `Value` | `string?` | ≤۲۰۰۰ | به‌صورت متن؛ تصویر مسیر ذخیره می‌کند |
| `Group` | `SettingGroup` | `General`، `SEO`، `Contact`، `Home` | پنل هر بار یک گروه را ویرایش می‌کند |
| `DataType` | `SettingDataType` | `String`، … | به ادیتور می‌گوید مقدار را چطور رندر کند |
| `IsPublic` | `bool` | پیش‌فرض false | ردیف عمومی می‌تواند برای layout سایت کش شود |
| `Description` | `string?` | ≤۵۰۰ | راهنمای فارسی پنل |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. ۳۸ پیش‌فرض سید می‌شوند |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-40"></a>

## ۱۰. محتوا

<a id="sec-41"></a>

### ۱۰.۱ Faq — `content.Faqs`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `FaqId` (long) | PK، identity | — |
| `Title` | `string` | الزامی، ≤۲۰۰ | پرسش |
| `Description` | `string` | الزامی، ≤۲۰۰۰ | پاسخ |
| `DisplayOrder` | `int` | ≥۰ | ترتیب در `/faq` |
| `IsActive` | `bool` | پیش‌فرض true | در false پنهان |
| `IsDeleted` | `bool` (`boolean`) | not null، پیش‌فرض false؛ فیلتر global آن را حذف می‌کند | ردیف به سطل زباله رفته اما در جدول می‌ماند. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | همراه فلگ توسط `MarkDeleted` یا interceptor ست می‌شود |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | حسابی که حذف نرم را انجام داده؛ interceptor پر می‌کند |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | الزامی، UTC | قبل از درج توسط `AuditableEntityInterceptor` پر می‌شود؛ هرگز توسط کلاینت. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | حسابی که ردیف را ساخته؛ برای ردیف‌های سیستمی/سید تهی |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable، UTC | هنگام درج تهی می‌ماند؛ با اولین به‌روزرسانی واقعی پر می‌شود |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | حسابی که آخرین به‌روزرسانی را انجام داده |

<a id="sec-45"></a>

## ۱۱. پشتیبانی

<a id="sec-46"></a>

### ۱۱.۱ TicketDepartment — `support.TicketDepartments`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `TicketDepartmentId` (long) | PK، identity | — |
| `Name` | `string` | الزامی، ≤۱۰۰، یکتا بین ردیف‌های حذف‌نشده | عنوان واحد پشتیبانی («پشتیبانی فنی») |
| `Description` | `string?` | اختیاری، ≤۳۰۰ | راهنمای زیر لیست انتخاب دپارتمان |
| `IsActive` | `bool` | پیش‌فرض true | دپارتمان غیرفعال در فرم تیکت جدید دیده نمی‌شود؛ تیکت‌های قبلی معتبر می‌مانند |
| `DisplayOrder` | `int` | ≥۰ | ترتیب نمایش در فرم کاربر و پنل |
| `Topics` / `Tickets` | Navigation ۱:n | — | موضوع‌ها و تیکت‌های این دپارتمان |
| `IsDeleted` / `DeletedAt` / `DeletedBy` | — | حذف نرم | دپارتمانی که تیکت باز دارد قابل حذف نیست |
| `CreatedAt` / `CreatedBy` / `UpdatedAt` / `UpdatedBy` | audit | — | توسط `AuditableEntityInterceptor` پر می‌شوند |

<a id="sec-47"></a>

### ۱۱.۲ TicketTopic — `support.TicketTopics`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `TicketTopicId` (long) | PK، identity | — |
| `DepartmentId` | `TicketDepartmentId` (long) | FK الزامی → `support.TicketDepartments` | دپارتمان مالک |
| `Title` | `string` | الزامی، ≤۱۵۰، یکتا در هر دپارتمان | عنوان موضوع |
| `Priority` | `TicketPriority` | `Low=1`، `Normal=2`، `High=3` | در لحظه ثبت روی تیکت کپی می‌شود |
| `IsActive` | `bool` | پیش‌فرض true | تاپیک غیرفعال برای ثبت/ارجاع جدید دیده نمی‌شود |
| `DisplayOrder` | `int` | ≥۰ | ترتیب داخل دپارتمان |
| `IsDeleted` / `DeletedAt` / `DeletedBy` | — | حذف نرم | تاپیک دارای تیکت باز حذف نمی‌شود |

<a id="sec-48"></a>

### ۱۱.۳ Ticket — `support.Tickets` (ریشه Aggregate)

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `TicketId` (Guid) | PK، تولید در `Ticket.Create` | کلید مسیر: `/profile/tickets/{id:guid}` |
| `Number` | `long` | یکتا؛ Sequence `support.TicketNumbers` از ۱۰۰۰ | فقط نمایش و جستجو (`#1042`) |
| `UserId` | `UserId` (Guid) | FK الزامی → `identity.Users` | مالک تیکت |
| `DepartmentId` / `TopicId` | `TicketDepartmentId` / `TicketTopicId` | FK الزامی | تاپیک همیشه متعلق به دپارتمان فعلی است |
| `Subject` | `string` | الزامی، ≤۲۰۰ | متن ساده پاک‌سازی‌شده |
| `Priority` | `TicketPriority` | الزامی | Snapshot از تاپیک؛ کارشناس می‌تواند عوض کند |
| `Status` | `TicketStatus` | `Open`، `Answered`، `CustomerReplied`، `Closed` | فقط با متدهای دامنه تغییر می‌کند |
| `LastMessageAt` | `DateTime` | الزامی، UTC | مبنای مرتب‌سازی صف انتظار |
| `LastStaffReplyAt` | `DateTime?` | nullable | زمان آخرین پاسخ کارشناس |
| `ClosedAt` / `ClosedBy` | `DateTime?` / `UserId?` | nullable | Check constraint: `(Status = 4) = (ClosedAt IS NOT NULL)` |
| `Messages` | `IReadOnlyCollection<TicketMessage>` | ۱:n | روی فیلد خصوصی `_messages` |
| `IsDeleted` / `DeletedAt` / `DeletedBy` | — | حذف نرم | فقط از پنل مدیریت |

رفتارهای دامنه: `Create`، `AddCustomerReply` (بازگشایی تیکت بسته تا ۷ روز)، `AddStaffReply`، `ChangeDepartment` (پیام سیستمی خط زمانی)، `ChangePriority`، `Close`، `MarkDeleted` / `Restore`. خصوصیت‌های محاسباتی `IsClosed`، `IsAwaitingStaff`، `IsAwaitingCustomer` و `CanBeReopenedAt` ذخیره نمی‌شوند.

<a id="sec-49"></a>

### ۱۱.۴ TicketMessage — `support.TicketMessages`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `TicketMessageId` (long) | PK، identity | — |
| `TicketId` | `TicketId` (Guid) | FK الزامی، Cascade | تیکت والد |
| `AuthorId` | `UserId` (Guid) | FK الزامی → `identity.Users`، Restrict | نویسنده یا کارشناس رویداد سیستمی |
| `Type` | `TicketMessageType` | `Reply=1`، `System=2`، پیش‌فرض `Reply` | `System` نوار اطلاع‌رسانی وسط‌چین است |
| `IsStaff` | `bool` | الزامی | در نمای کاربر نام کارشناس با «پشتیبانی وایلند» جایگزین می‌شود |
| `Body` | `string` | الزامی، ≤۴۰۰۰ | متن ساده؛ پیام بدون متن مجاز نیست |
| `Attachments` | `IReadOnlyCollection<TicketAttachment>` | ۰ تا ۳ | برای `System` همیشه خالی |

ساخت پیام فقط از داخل `Ticket` ممکن است (`internal`). پیام‌ها ویرایش یا حذف نرم ندارند.

<a id="sec-50"></a>

### ۱۱.۵ TicketAttachment — `support.TicketAttachments`

| فیلد | نوع | محدودیت | نکته |
|---|---|---|---|
| `Id` | `TicketAttachmentId` (long) | PK، identity | کلید مسیر محافظت‌شده |
| `MessageId` | `TicketMessageId` (long) | FK الزامی، Cascade | پیام مالک |
| `FileName` | `string` | الزامی، ≤۲۵۶ | نام نمایشی پس از پاک‌سازی |
| `StoragePath` | `string` | الزامی، ≤۵۱۲ | کلید ذخیره‌سازی سمت سرور؛ نه مسیر فیزیکی |
| `ContentType` | `string` | الزامی، ≤۱۲۸ | MIME تأییدشده از امضای فایل |
| `Size` | `long` | >۰ | سقف پیش‌فرض ۵ مگابایت (`Support:MaxAttachmentSizeBytes`) |

پیوست فقط از `/media/support/{attachmentId}` و پس از تأیید مالکیت تیکت یا مجوز `ticket.view` سرو می‌شود. Purge فیزیکی تیکت فایل‌های دیسک را هم پاک می‌کند.

<a id="sec-42"></a>

## ۱۲. Enumها

| Enum | مقادیر |
|---|---|
| `DisplayStatus` | `Draft`، `Published`، `Hidden` |
| `DiscountType` | `None`، `Percentage`، `FixedAmount` |
| `CouponType` | `Percentage`، `FixedAmount` |
| `PaymentMethod` | `BankGateway`، `ZarinPal`، `SnappPay` |
| `PaymentStatus` | `Pending`، `Successful`، `Failed`، `Cancelled` |
| `OrderStatus` | `Pending`، `Paid`، `Cancelled`، `Failed` |
| `EpisodeWatchStatus` | `NotWatched`، `InProgress`، `Watched`، `Locked` |
| `Gender` | `Male`، `Female` |
| `OtpPurpose` | `Login`، `PasswordReset`، `PhoneBinding` |
| `SettingGroup` | `General`، `SEO`، `Contact`، `Home` |
| `SettingDataType` | `String`، … |
| `TicketPriority` | `Low=1`، `Normal=2`، `High=3` |
| `TicketStatus` | `Open=1`، `Answered=2`، `CustomerReplied=3`، `Closed=4` |
| `TicketMessageType` | `Reply=1`، `System=2` |

<a id="sec-43"></a>

## ۱۳. خلاصه روابط

```
User 1─1 UserProfile
User 1─1 InstructorProfile
User 1─n ExternalLogin, UserRole, UserCourse, UserEpisodeProgress, FavoriteCourse, Comment, Order, Invoice
User n─n Role via UserRole
Role n─n Permission via RolePermission

Category 1─n Category (self) ; Category n─n Course via CourseCategory
Course n─n InstructorProfile via CourseInstructor
Course 1─n CourseSection 1─n Episode 1─n EpisodeAttachment
Course 1─n CourseFaq
Course 1─n OrderItem / InvoiceItem (by CourseId)

Order 1─n OrderItem ; Order 1─n Payment
Order 1─1 Invoice
Invoice 1─n InvoiceItem
Coupon 1─n Order

BlogCategory 1─n BlogCategory (self) ; BlogCategory 1─n BlogPost
BlogPost 1─n Comment ; Course 1─n Comment

TicketDepartment 1─n TicketTopic ; TicketDepartment 1─n Ticket
TicketTopic 1─n Ticket
User 1─n Ticket, TicketMessage
Ticket 1─n TicketMessage 1─n TicketAttachment
```

<a id="sec-44"></a>

## ۱۴. نکات mapping و کوئری

- همه mappingها در `Persistence/Configurations` هستند؛ روی موجودیت‌ها data annotation نیست.
- فیلتر حذف نرم در `OnModelCreating` روی هر نوع `ISoftDeletable` خودکار اعمال می‌شود.
- کلیدهای wrapped تولید مقدار provider را برمی‌گردانند (`OnAdd`، identity برای کلید عددی).
- خواندن Dapper از همان identifier handlerهای ثبت‌شده در استارت استفاده می‌کند، پس کوئری خام همان نوع دامنه EF Core را می‌دهد.
- یکتایی‌هایی که قاعده دامنه نیستند در mapping هستند: تلفن/ایمیل کاربر، جفت ارائه‌دهنده، کد کوپن، authority/tracking پرداخت، slug دوره/مقاله/دسته، شماره فاکتور و همه جفت‌های join.
- شماره تیکت را Sequence `support.TicketNumbers` (شروع ۱۰۰۰) تولید می‌کند؛ کلید مسیر همان `TicketId` است.
- ایندکس‌های تیکت: `Number` (یکتا)، `(UserId, LastMessageAt DESC)`، `(Status, Priority, LastMessageAt DESC)`، `DepartmentId`، `TopicId` و `(TicketId, CreatedAt)` روی پیام‌ها.

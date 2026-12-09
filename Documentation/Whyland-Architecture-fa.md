# وایلند — معماری

> این سند وضعیت پیاده‌سازی‌شده در همین کامیت را توصیف می‌کند. مرجع نهایی، خود سورس است.

<!-- toc:start -->
## فهرست مطالب

- [۱. ساختار Solution](#sec-1)
- [۲. قواعد لایه‌ها](#sec-2)
  - [۲.۱ دامنه](#sec-3)
  - [۲.۲ اپلیکیشن](#sec-4)
  - [۲.۳ زیرساخت](#sec-5)
  - [۲.۴ وب](#sec-6)
- [۳. نمای کلی مدل داده](#sec-7)
- [۴. دغدغه‌های عرضی](#sec-8)
  - [۴.۱ الگوی Result](#sec-9)
  - [۴.۲ اعتبارسنجی](#sec-10)
  - [۴.۳ بومی‌سازی](#sec-11)
  - [۴.۴ کش و سبد خرید](#sec-12)
  - [۴.۵ امنیت](#sec-13)
  - [۴.۶ مشاهده‌پذیری](#sec-14)
  - [۴.۷ پشتیبانی و SignalR](#sec-45)
- [۵. کارهای پس‌زمینه](#sec-15)
- [۶. محدودیت‌های آگاهانه](#sec-16)

---

<!-- toc:end -->

<a id="sec-1"></a>

## ۱. ساختار Solution

فایل `Whyland.slnx` هفت پروژه دارد. وابستگی‌ها به سمت داخل است: دامنه چیزی از EF Core، HTTP یا Razor نمی‌داند.

```
Whyland.Web ─────────────► Whyland.Infrastructure ──► Whyland.Application ──► Whyland.Domain ──► Whyland.Shared
      │                            │
      └────────────────────────────┘
Whyland.Sms (مستقل)        Whyland.Sms.Provider (کتابخانه کلاینت HTTP)
```

| پروژه | مسئولیت |
|---|---|
| `Whyland.Shared` | ابتدایی‌های بدون وابستگی به فریم‌ورک: `Result`/`Error`، DTOها، فیلترها، enumها، ثابت‌ها، ابزار متن (`Digits`، `PhoneNormalizer`). |
| `Whyland.Domain` | موجودیت‌ها، شناسه‌های strongly-typed، خطاهای دامنه، قراردادهای ریپازیتوری، enumها و قواعد دامنه. بدون attribute پایگاه‌داده و بدون I/O. |
| `Whyland.Application` | فیچرهای CQRS (MediatR)، اعتبارسنج‌ها (FluentValidation)، رفتارهای پایپ‌لاین، پورت‌های اپلیکیشن (ذخیره‌سازی، پیامک، پرداخت، کش، ویدیو)، گزینه‌ها، سرویس قیمت‌گذاری و انقضای سفارش. |
| `Whyland.Infrastructure` | EF Core + PostgreSQL، کوئری‌ساز Dapper، ریپازیتوری‌ها، Unit of Work، سبد و کش Redis، ذخیره‌سازی تصویر/ویدیو/پیوست، درگاه زرین‌پال، PDF فاکتور، منابع بومی‌سازی، سیدرها و آداپترهای مشاهده‌پذیری. |
| `Whyland.Web` | میزبان ASP.NET Core: کنترلرهای MVC عمومی، ناحیه Razor Pages مدیریت، احراز هویت/مجوز، پاک‌سازی ورودی، محدودیت نرخ، Serilog/OpenTelemetry و probeهای سلامت. |
| `Whyland.Sms` | سرویس مستقل ASP.NET Core: API نسخه‌دار پیامک، شبیه‌ساز در حافظه، داشبورد عملیاتی (ورود با کوکی) و فید زنده SignalR. |
| `Whyland.Sms.Provider` | کلاینت HTTP مبتنی بر Refit برای قرارداد v1 پیامک؛ بدون منطق کسب‌وکار وایلند. |

<a id="sec-2"></a>

## ۲. قواعد لایه‌ها

<a id="sec-3"></a>

### ۲.۱ دامنه

- هر Aggregate فقط از طریق فکتوری ثابت (`Create`) ساخته می‌شود که `Result<T>` برمی‌گرداند؛ سازنده‌ها برای EF خصوصی‌اند.
- تغییرات از طریق متدهای گویا انجام می‌شود (`Update`، `MarkDeleted`، `Restore`، `SetVideo`، `MarkPaid` و …) که پیش از تخصیص اعتبارسنجی می‌کنند.
- شناسه‌ها value object هستند (`CourseId`، `UserId` و …)؛ `long`/`Guid` خام به API دامنه راه پیدا نمی‌کند.
- قواعدی که به پایگاه‌داده نیاز دارند (یکتایی، ارجاع) در لایه اپلیکیشن اعمال می‌شوند، نه داخل موجودیت.
- خطاها کد پایدار دارند (`Course.InvalidSlug`) و دامنه برای خطاهای قابل انتظار exception پرتاب نمی‌کند.

<a id="sec-4"></a>

### ۲.۲ اپلیکیشن

- برای هر use case یک پوشه فیچر: `Features/<Area>/<Entity>/Commands|Queries/<UseCase>/`.
- Command/Query از نوع `record` است؛ هندلرها `ICommandHandler<,>` یا `IQueryHandler<,>` را پیاده می‌کنند.
- ترتیب پایپ‌لاین (از بیرون به داخل): `LoggingBehavior` → `PerformanceBehavior` → `ErrorLocalizationBehavior` → `ValidationBehavior` → هندلر.
- کنترلرها و page modelها هرگز به `DbContext` دست نمی‌زنند؛ از طریق `IDispatcher` (واسط نازک MediatR) پیام می‌فرستند.
- پورت‌ها در `Application/Common/Abstractions` تعریف می‌شوند (مثل `IImageStorageService`، `IPaymentGateway`، `ICartStore`) و Infrastructure آداپتر آن‌ها را می‌دهد.

<a id="sec-5"></a>

### ۲.۳ زیرساخت

- یک `WhylandDbContext`؛ مپینگ‌ها در `Persistence/Configurations` به تفکیک موجودیت.
- جدول‌های مدیریتی پرمصرف با Dapper (`DapperFluentQueryBuilder`) و ستون/عملگرهای whitelist خوانده می‌شوند؛ نوشتن با EF Core و از طریق Aggregate، ریپازیتوری و Unit of Work.
- `AuditableEntityInterceptor` مقادیر `CreatedAt/By` و `UpdatedAt/By` را می‌زند و حذف فیزیکی `ISoftDeletable` را به حذف نرم تبدیل می‌کند.
- فیلتر سراسری کوئری، ردیف‌های `IsDeleted == true` را از کوئری‌های عادی پنهان می‌کند؛ صفحات سطل زباله از `IgnoreQueryFilters()` استفاده می‌کنند.
- شناسه‌های strongly-typed با Conventionهای EF و هندلرهای Dapper (یک‌بار در استارتاپ) ترجمه می‌شوند.

<a id="sec-6"></a>

### ۲.۴ وب

- دو مدل برنامه‌نویسی در یک میزبان: کنترلرهای MVC برای سایت عمومی و Razor Pages زیر `Areas/Admin/Pages` برای پنل.
- `StartupHost` ریشه ترکیب است؛ `Program` اپ را می‌سازد، در صورت نبود کلید گوگل یک هشدار لاگ می‌کند، `InitializeDatabaseAsync()` را اجرا و اپ را start می‌کند.
- صفحات مدیریت دو لایه محافظت دارند: سیاست `AdminPanelAccess` (Convention پوشه ناحیه، نیازمند `dashboard.view`) و attribute `[HasPermission]` روی هر صفحه؛ هندلرهای نوشتن نیز `DenyUnlessAsync(<کلید مشخص>)` را صدا می‌زنند.
- ورودی عمومی در زمان model binding پاک‌سازی می‌شود: متن ساده همه تگ‌ها را از دست می‌دهد و `[RichText]` فقط allowlist ادیتور را نگه می‌دارد. فیلدهای هم‌شکل اعتبارنامه (`password`، `code`، `token` و …) عمداً بازنویسی نمی‌شوند.
- Claimهای مجوز حداکثر هر یک دقیقه از پایگاه‌داده تازه می‌شوند؛ مجوزی که بعداً داده شود بدون ورود مجدد به نشست فعال می‌رسد.
- یک SignalR hub احراز هویت‌شده با کوکی روی `/hubs/support` رویدادهای تیکت را به گروه مشتری (`user:{id}`، `ticket:{id}:customer`) و گروه کارشناسان (`support-staff`، `ticket:{id}:staff`) می‌فرستد؛ عضویت در گروه تیکت فقط با مالکیت یا `ticket.view` ممکن است.

<a id="sec-7"></a>

## ۳. نمای کلی مدل داده

نه schema پایگاه‌داده، حوزه‌های مرزبندی‌شده را گروه می‌کنند:

| Schema | جدول‌ها |
|---|---|
| `identity` | `Users`، `UserProfiles`، `InstructorProfiles`، `ExternalLogins`، `OtpRequests`، `Roles`، `Permissions`، `UserRoles`، `RolePermissions` |
| `catalog` | `Categories`، `Courses`، `CourseCategories`، `CourseInstructors`، `CourseSections`، `Episodes`، `EpisodeAttachments`، `CourseFaqs` |
| `commerce` | `Orders`، `OrderItems`، `Payments`، `Invoices`، `InvoiceItems`، `Coupons` |
| `learning` | `UserCourses`، `UserEpisodeProgresses` |
| `blog` | `BlogCategories`، `BlogPosts` |
| `interactions` | `Comments`، `FavoriteCourses` |
| `settings` | `SiteSettings` |
| `content` | `Faqs` |
| `support` | `TicketDepartments`، `TicketTopics`، `Tickets`، `TicketMessages`، `TicketAttachments` |

فهرست کامل ستون‌ها و قواعد در [Whyland-Entities-fa.md](Whyland-Entities-fa.md) آمده است.

<a id="sec-8"></a>

## ۴. دغدغه‌های عرضی

<a id="sec-9"></a>

### ۴.۱ الگوی Result

خطاهای قابل انتظار به‌صورت `Result` / `Result<T>` با `Error` شامل `Code`، `Description`، `Type` و آرگومان‌های اختیاری منتقل می‌شوند. لایه وب خطا را به پاکت JSON (پنل)، toast (فرم‌های عمومی) یا status code (مدیا) تبدیل می‌کند. exceptionهای غیرمنتظره به middleware صفحه خطا می‌رسند.

<a id="sec-10"></a>

### ۴.۲ اعتبارسنجی

Validatorهای FluentValidation به‌صورت خودکار ثبت و توسط `ValidationBehavior` اجرا می‌شوند؛ خطاها پیش از رسیدن به هندلر در یک `Error` تجمیع می‌شوند. اعتبارسنجی دامنه هم بعد از آن اجرا می‌شود، پس حتی اگر فراخواننده validator را دور بزند، قواعد پابرجاست.

<a id="sec-11"></a>

### ۴.۳ بومی‌سازی

متن خطاها از فایل‌های embed‌شده `src/Whyland.Infrastructure/Localization/Resources/*.fa-IR.localization.json` در یک کاتالوگ تغییرناپذیر (`IErrorLocalizer`) بارگذاری می‌شوند. زبان UI فارسی است؛ رشته‌های انگلیسی فقط در کامنت کد و مستندات هستند.

<a id="sec-12"></a>

### ۴.۴ کش و سبد خرید

Redis با یک multiplexer و `abortConnect=false` ثبت می‌شود: کش در دسترس نباشد هزینه تأخیر دارد، نه از دست رفتن سرویس. سبد خرید یک سند Redis به‌ازای هر کاربر (`ICartStore`) است، نه یک ورودی کش؛ خطای نوشتن آن گزارش می‌شود و بی‌صدا نمی‌ماند.

<a id="sec-13"></a>

### ۴.۵ امنیت

| کنترل | پیاده‌سازی |
|---|---|
| هش رمز | BCrypt (`BCryptPasswordHasher`) |
| ذخیره OTP | فقط هش؛ انقضا، سقف تلاش و cooldown ارسال مجدد |
| احراز هویت کوکی | HttpOnly، `SameSite=Lax`، `Secure` خارج از Development، کشویی ۷ روزه |
| ورود خارجی | کوکی موقت `Whyland.External` (۱۰ دقیقه)، لینک با subject id |
| CSRF | توکن Antiforgery در فرم‌ها؛ بررسی Origin/Referer در endpointهای JSON بدون توکن |
| محدودیت نرخ | پنجره ثابت به‌ازای کاربر (یا IP): auth ۲۰/دقیقه، media ۱۲۰/دقیقه، coupon ۲۰/دقیقه |
| هدرها | `nosniff`، `X-Frame-Options: DENY`، Referrer Policy، Permissions Policy، COOP |
| مدیای مدیریت | مسیر `/uploads/media` در پایپ‌لاین بسته است؛ فایل فقط از `/media/...` و پس از مجوز سرو می‌شود |
| اعتبارسنجی آپلود | بررسی امضا/دیکد، سقف حجم و پسوند، نام تولیدشده در سرور |

<a id="sec-14"></a>

### ۴.۶ مشاهده‌پذیری

- Serilog لاگ ساخت‌یافته در کنسول/فایل و در صورت تنظیم، همان رویدادها را با OTLP می‌فرستد.
- OpenTelemetry trace و metric را به collector می‌فرستد؛ instrumentation شامل ASP.NET Core، HttpClient، Npgsql، runtime و مترهای اختصاصی auth/payment است.
- `/health` (همه بررسی‌ها)، `/health/live` (فقط پروسه)، `/health/ready` (PostgreSQL + پوشه آپلود) و `/metrics` در صورت فعال بودن.
- آستانه کندی: درخواست ۱۰۰۰ms، هندلر ۵۰۰ms، SQL ۲۵۰ms، HTTP خروجی ۱۰۰۰ms.

<a id="sec-45"></a>

### ۴.۷ پشتیبانی و SignalR

سیستم تیکتینگ یک زیرسیستم کامل است: دپارتمان و موضوع به‌عنوان پیکربندی پویا (موضوع اولویت پیش‌فرض را نگه می‌دارد)، Aggregate `Ticket` با وضعیت‌های `Open`/`Answered`/`CustomerReplied`/`Closed`، پیام‌های تغییرناپذیر و پیوست محافظت‌شده. شماره تیکت از Sequence پایگاه‌داده می‌آید و کلید مسیر `Guid` است.

- سمت مشتری: کنترلر `ProfileController` مسیرهای `profile/tickets`، `profile/tickets/new`، `profile/tickets/{id:guid}`، `/reply`، `/close` را دارد؛ مالکیت تیکت در هندلر خواندن و در متد دامنه چک می‌شود.
- سمت کارشناس: Razor Pages در `Areas/Admin/Pages/Support` (تیکت‌ها، جزئیات، دپارتمان‌ها و موضوعات و سطل زباله) با مجوزهای `ticket.view`، `ticket.reply`، `ticket.delete` و `ticket.department.manage`.
- اعلان زنده: پس از commit و از طریق `ITicketNotifier` → `SignalRTicketNotifier`؛ خطای transport لاگ می‌شود و نتیجه تجاری را خراب نمی‌کند.
- فایل پیوست از `IAttachmentStorageService` و فقط از `/media/support/{attachmentId}` پس از مجوز سرو می‌شود؛ سقف حجم و تعداد از `SupportOptions` می‌آید.

<a id="sec-15"></a>

## ۵. کارهای پس‌زمینه

دو `IHostedService` داخل پروسه وب اجرا می‌شوند:

| سرویس | کار |
|---|---|
| `PendingOrderExpirationService` | هر `Payment:ExpirationSweepIntervalSeconds`، `PendingOrderExpirationProcessor` را صدا می‌زند: سفارش‌های Pending منقضی را لغو، پرداخت‌های Pending آن‌ها را لغو و رزرو کد تخفیف را آزاد می‌کند؛ هر سفارش یک تراکنش. |
| `SlowDatabaseTelemetryService` | به `ActivitySource` نپگش گوش می‌دهد و کوئری‌های کندتر از `Observability:SlowDbQueryThresholdMs` را گزارش می‌کند. |

صف خارجی وجود ندارد. کاری که باید از ری‌استارت پروسه جان سالم ببرد مدل نشده است.

<a id="sec-16"></a>

## ۶. محدودیت‌های آگاهانه

این‌ها مرز طراحی فعلی‌اند، نه باگ:

1. **ذخیره‌سازی فایل محلی.** تصاویر، ویدیوها و پیوست‌ها روی فایل‌سیستم کانتینر (`wwwroot/uploads`) و پشت یک abstraction ذخیره می‌شوند؛ آداپتر S3 وجود ندارد.
2. **سرویس پیامک در حافظه است.** شبیه‌ساز پیام‌ها/قالب‌ها را در `ConcurrentDictionary` محدود نگه می‌دارد؛ ری‌استارت آن‌ها را پاک می‌کند.
3. **دو روش پرداخت نمایشی‌اند.** `BankGateway` و `SnappPay` نمایش داده می‌شوند اما با `SimulatedPaymentGateway` تسویه می‌شوند؛ فقط `ZarinPal` به ارائه‌دهنده واقعی (به‌صورت پیش‌فرض sandbox) وصل است.
4. **گردش پرداخت به مدرس وجود ندارد.** فیلدهای شبا/حساب مدرس فقط داده پروفایل‌اند.
5. **Sweep انقضا تک‌گرهی است.** worker میزبان قفل توزیع‌شده ندارد؛ چند replica وب تعداد sweepها را زیاد می‌کند (البته گذارها اتمیک می‌مانند).

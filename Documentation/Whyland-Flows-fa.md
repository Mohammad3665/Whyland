# وایلند — فلوی عملیات‌ها

> مسیرهای درخواستی که کد واقعاً پیاده کرده است، از کلیک مرورگر تا پایگاه‌داده و برگشت. نام routeها از کنترلرها و Razor Pages گرفته شده‌اند؛ هرجا مجوز لازم است ذکر شده.

<!-- toc:start -->
## فهرست مطالب

- [۱. نقشه سایت عمومی](#sec-1)
  - [۱.۱ فیلتر کاتالوگ](#sec-2)
  - [۱.۲ تصمیم دسترسی صفحه دوره](#sec-3)
- [۲. فلوی ورود و حساب](#sec-4)
- [۳. سبد خرید](#sec-5)
- [۴. Checkout و پرداخت](#sec-6)
  - [۴.۱ مرحله ۱ — اطلاعات](#sec-7)
  - [۴.۲ مرحله ۲ — پرداخت](#sec-8)
  - [۴.۳ مرحله ۳ — callback و تسویه](#sec-9)
  - [۴.۴ درگاه شبیه‌سازی‌شده](#sec-10)
  - [۴.۵ Worker انقضا](#sec-11)
  - [۴.۶ خلاصه نتیجه پرداخت](#sec-12)
- [۵. ناحیه دانشجو](#sec-13)
  - [۵.۱ پخش و پیشرفت](#sec-14)
- [۶. دیدگاه‌ها و علاقه‌مندی](#sec-15)
- [۷. Pipeline مدیا](#sec-16)
- [۸. پنل مدیریت](#sec-17)
  - [۸.۱ توالی استاندارد CRUD](#sec-18)
  - [۸.۲ ترتیب نمایش](#sec-19)
  - [۸.۳ چرخه عمر دوره](#sec-20)
  - [۸.۴ تغییرناپذیری فاکتور](#sec-21)
- [۹. تنظیمات و رندر عمومی](#sec-22)
- [۱۰. جستجو](#sec-23)
- [۱۱. مدیریت خطا](#sec-24)
- [۱۲. تیکت‌های پشتیبانی](#sec-45)

---

<!-- toc:end -->

<a id="sec-1"></a>

## ۱. نقشه سایت عمومی

| Route | کنترلر / صفحه | دسترسی | کار |
|---|---|---|---|
| `GET /` | `HomeController.Index` | عمومی | صفحه خانه از `SiteSettings` + دوره‌های ویژه/شگفت‌انگیز + آخرین مقالات |
| `GET /courses` | `CoursesController.Index` | عمومی | کاتالوگ منتشرشده با جستجو، دسته، مدرس، قیمت، مرتب‌سازی، فیلترساز عمومی و صفحه‌بندی |
| `GET /courses/{slug}` | `CoursesController.Details` | عمومی (تشخیص خریدار/کارمند) | صفحه دوره، سرفصل، انتخاب پخش‌کننده، دیدگاه‌ها و دکمه علاقه‌مندی |
| `POST /courses/{id}/progress` | `CoursesController.Progress` | وارد شده | ذخیره موقعیت پخش (حداکثر ۸۶۴۰۰ ثانیه) |
| `POST /courses/{id}/wishlist` | `CoursesController.Wishlist` | وارد شده | افزودن/حذف علاقه‌مندی و بازگشت به دوره |
| `POST /courses/{id}/comments` | `CoursesController.AddComment` | وارد شده | دیدگاه یا پاسخ روی دوره |
| `POST /courses/{id}/comments/{commentId}/delete` | `CoursesController.DeleteComment` | وارد شده (مالک) | حذف نرم دیدگاه خود |
| `GET /blog`، `GET /blog/{slug}` | `BlogController` | عمومی | مقاله‌های منتشرشده، سایدبار، جستجو، مرتب‌سازی، صفحه‌بندی؛ مقاله + دیدگاه‌ها |
| `POST /blog/{id}/comments`، `.../{commentId}/delete` | `BlogController` | وارد شده | دیدگاه مقاله و حذف دیدگاه خود |
| `GET /faq` | `FaqController.Index` | عمومی | سوالات متداول فعال سایت به ترتیب نمایش |
| `GET /contact` | `ContactController.Index` | عمومی | صفحه تماس استاتیک |
| `GET /search/autocomplete?q=&scope=all\|courses\|blogs` | `SearchController` | عمومی | پیشنهاد JSON: ۵ مورد در هر بخش ترکیبی، ۶ مورد در یک scope |
| `GET /media/episodes/{id}/video` | `MediaController.EpisodeVideo` | مالکیت / پیش‌نمایش رایگان / کارکنان | استریم MP4 محافظت‌شده یا redirect به URL خارجی مجاز |
| `GET /media/attachments/{id}` | `MediaController.Attachment` | مالکیت / کارکنان | استریم پیوست محافظت‌شده |
| `GET /health`، `/health/live`، `/health/ready`، `/metrics` | endpointهای عملیاتی | عمومی | probeها و متریک |

<a id="sec-2"></a>

### ۱.۱ فیلتر کاتالوگ

`PublicCourseCatalogOptions` خواص قابل فیلتر را whitelist می‌کند و `sort` (`newest`، `oldest`، `cheapest`، `expensive`، `popular`) و `price` (`all`، `free`، `paid`) را نرمال می‌کند. فیلترساز حداکثر ۱۰ شرط اضافه می‌کند؛ فیلد ناشناخته، عملگر نامعتبر، مقدار خالی یا لیست پر، URL فعلی را بدون تغییر می‌گذارد. صفحه خارج از محدوده روی یک صفحه واقعی می‌نشیند.

<a id="sec-3"></a>

### ۱.۲ تصمیم دسترسی صفحه دوره

`GetCoursePageQuery` ورودی `(slug, viewerId, isStaff, episodeId)` می‌گیرد و دوره + فلگ‌های `Viewer` + `ActiveEpisodeId` برمی‌گرداند. فقط دوره منتشرشده قابل دسترسی است (کارکنان پیش‌نمایش دارند). View هرگز کلید ذخیره‌سازی نمی‌گیرد — فقط شناسه اپیزودی که پخش‌کننده از `/media/...` می‌خواهد.

<a id="sec-4"></a>

## ۲. فلوی ورود و حساب

```
OTP:        /Account/SendCode → /Account/VerifyCode → [/Account/CompleteRegistration]
رمز:        /Account/LoginWithPassword
گوگل:       /Account/ExternalChallenge → Google → /signin-google → /Account/ExternalCallback
بازیابی:    /Password/Forgot → /Password/ForgotConfirm
اولین رمز:  /Password/SetPassword  (+ SendPhoneCode / VerifyPhoneCode)
تغییر:      /Password/Change
خروج:       POST /Account/Logout
```

جزئیات هر مسیر، قواعد قفل و mapping claimهای گوگل در [Whyland-Auth-Setup-fa.md](Whyland-Auth-Setup-fa.md).

<a id="sec-5"></a>

## ۳. سبد خرید

همه اعمال نیازمند ورود‌اند؛ شناسه کاربر همیشه از کوکی می‌آید.

| عمل | رفتار |
|---|---|
| `GET /Cart` | سبد Redis را قیمت‌گذاری و رندر می‌کند (یا حالت خالی) |
| `POST /Cart/Add?courseId=&quantity=` | یک صندلی اضافه می‌کند؛ quantity به ۱ نرمال می‌شود (دوره یک حق تک‌نفره است). اگر دوره قابل خرید نباشد یا قبلاً خریداری شده باشد خطا می‌دهد |
| `POST /Cart/Remove?courseId=` | حذف ردیف |
| `POST /Cart/ApplyCoupon?code=` | فقط کد ذخیره می‌شود؛ مبلغ سمت سرور دوباره حساب می‌شود. محدودیت نرخ (`coupon`، ۲۰/دقیقه) |
| `POST /Cart/RemoveCoupon` | حذف کد و بازگشت به مبلغ بدون تخفیف |
| `POST /Cart/Clear` | خالی کردن سبد |

`CartPricing` تنها مسیر قیمت‌گذاری است که صفحه سبد و checkout از آن استفاده می‌کنند:

1. خواندن سبد Redis (`ICartStore`).
2. خواندن ردیف‌های فعلی دوره و حذف خطوطی که دیگر قابل خرید نیستند یا قبلاً خریداری شده‌اند (سبد ذخیره‌شده هم پاک‌سازی می‌شود).
3. محاسبه قیمت مؤثر هر خط از قیمت/تخفیف دوره.
4. ارزیابی دوباره کد تخفیف ذخیره‌شده با subtotal، تاریخ و مصرف **فعلی**؛ کد نامعتبر حذف و گزارش می‌شود (`CouponRemoved`).
5. برگرداندن خطوط، subtotal، تخفیف کد و مبلغ نهایی.

قیمت‌ها هرگز از مرورگر پذیرفته نمی‌شوند.

<a id="sec-6"></a>

## ۴. Checkout و پرداخت

<a id="sec-7"></a>

### ۴.۱ مرحله ۱ — اطلاعات

`GET /Checkout` → `GetCheckoutSummaryQuery` → رندر فیلدهای مشتری، کارت کد تخفیف و خلاصه قیمت‌گذاری‌شده. سبد خالی یا خطای قیمت‌گذاری، با پیام به `/Cart` برمی‌گردد.

`POST /Checkout/ApplyCoupon` و `/Checkout/RemoveCoupon` دقیقاً مثل سبد عمل می‌کنند.

<a id="sec-8"></a>

### ۴.۲ مرحله ۲ — پرداخت

`GET /Checkout/Payment` روش‌های مجاز بر اساس configuration را نشان می‌دهد:

| `Payment:Provider` | روش‌ها | تسویه |
|---|---|---|
| `ZarinPal` | درگاه بانکی، **زرین‌پال** (پیش‌انتخاب)، اسنپ‌پی | زرین‌پال → ارائه‌دهنده واقعی/sandbox؛ دو روش دیگر → شبیه‌ساز درون‌پروسه |
| هر چیز دیگر (`Simulated`) | فقط درگاه بانکی | شبیه‌ساز درون‌پروسه |

`POST /Checkout/Pay?paymentMethod=` → `CreateOrderCommand`:

1. قیمت‌گذاری دوباره سبد (هرگز به total رندرشده اعتماد نمی‌شود).
2. نیاز به سبد غیرخالی، مبلغ مثبت، مشتری موجود و شماره تلفن (وگرنه `Checkout.PhoneRequired`).
3. ساخت `Order.Create(...)` با قیمت‌های فریزشده و `ExpiresAt = now + Payment:PendingOrderExpirationMinutes` (پیش‌فرض ۳۰).
4. ساخت `Payment` به مبلغ سفارش با روش انتخاب‌شده.
5. رزرو شرطی یک مصرف کد تخفیف (`TryReserveAsync`) که فقط تا وقتی ظرفیت مصرف هست انجام می‌شود.
6. ذخیره سفارش + پرداخت.
7. درخواست تلاش از درگاه (`RequestAsync`)، اتصال authority برگشتی و ذخیره دوباره.
8. redirect مرورگر به آدرس درگاه.

آدرس `callbackUrl` مطلق را کنترلر از scheme/host همان درخواست می‌سازد — لایه اپلیکیشن هرگز آدرس عمومی را حدس نمی‌زند.

<a id="sec-9"></a>

### ۴.۳ مرحله ۳ — callback و تسویه

`GET /Checkout/Callback?authority=&status=` (عمومی؛ ارائه‌دهنده مرورگر را اینجا می‌فرستد) →
`ProcessPaymentCallbackCommand`:

1. یافتن پرداخت با authority. ناشناخته → خطا و بازگشت به سبد.
2. انتخاب درگاهی که با روش **ذخیره‌شده** پرداخت می‌خواند؛ تلاش شبیه‌ساز هرگز با زرین‌پال تأیید نمی‌شود و برعکس.
3. اگر قبلاً `Successful` است: replay idempotent است؛ سفارش پرداخت‌شده برمی‌گردد (یا اگر سفارش Paid نیست خطا لاگ می‌شود).
4. اگر `Pending` نیست: نتیجه سفارش بدون نوشتن برگردانده می‌شود.
5. اگر `status != OK`: شکست تلاش — گذار اتمیک سفارش از Pending، علامت‌گذاری پرداخت شکست‌خورده، آزادسازی کد تخفیف و ذخیره.
6. اگر `status == OK`: **تأیید با ارائه‌دهنده** (`VerifyAsync`). query string فقط یک نشانه است.
7. تأیید ناموفق: همان مسیر شکست مرحله ۵.
8. موفقیت: علامت‌گذاری اتمیک سفارش به Paid (`TryMarkPaidAsync`). اگر پنجره Pending اول بسته شده باشد، پرداخت موفق ثبت می‌شود اما **دسترسی و فاکتور داده نمی‌شود** و خطا لاگ می‌شود.
9. پرداخت با reference ارائه‌دهنده Successful می‌شود.
10. اعطای `UserCourse` یک‌بار به‌ازای هر دوره (ثبت‌های موجود دست نمی‌خورند).
11. صدور فاکتور اگر سفارش فاکتور ندارد: snapshot مشتری، نام/قیمت خطوط، کد و تخفیف، مالیات `0`، شماره `WL-yyyyMMdd-<۱۲ کاراکتر اول هکس شناسه سفارش>`.
12. ذخیره؛ خالی کردن سبد Redis؛ انتشار `PaymentSucceeded`.

`GET /Checkout/Result/{id}` وضعیت پرداخت‌شده/ناموفق را نشان می‌دهد و به فاکتور لینک می‌دهد؛ دسترسی محدود به مالک واردشده است.

<a id="sec-10"></a>

### ۴.۴ درگاه شبیه‌سازی‌شده

`GET /checkout/simulate/{authority}` فقط authorityهای شروع‌شده با `SIM` را می‌پذیرد. صفحه «پرداخت موفق» و «ناموفق/انصراف» دارد؛ هر دو با GET به `/Checkout/Callback` با `status=OK` یا `NOK` می‌روند. پولی جابه‌جا نمی‌شود.

<a id="sec-11"></a>

### ۴.۵ Worker انقضا

`PendingOrderExpirationService` هر `ExpirationSweepIntervalSeconds` (۶۰ ثانیه) تیک می‌زند و `PendingOrderExpirationProcessor` را صدا می‌زند:

- تا `ExpirationBatchSize` (۱۰۰) سفارش Pending منقضی، حداکثر ۱۰ batch در هر تیک.
- برای هر سفارش در یک تراکنش: `TryCancelIfExpiredAsync` (فقط اگر هنوز Pending است)، لغو پرداخت‌های Pending و آزادسازی کد تخفیف.
- خطا لاگ و در sweep بعدی دوباره تلاش می‌شود.

<a id="sec-12"></a>

### ۴.۶ خلاصه نتیجه پرداخت

| سفارش | پرداخت | دسترسی | فاکتور | سبد |
|---|---|---|---|---|
| Paid | Successful | یک‌بار به‌ازای هر دوره | یک‌بار صادر | خالی |
| Failed / Cancelled | Failed / Cancelled | ندارد | ندارد | برای تلاش مجدد می‌ماند |
| منقضی پیش از callback | موفق ثبت می‌شود (دیرهنگام) | ندارد | ندارد | می‌ماند (سفارش لغو شده) |

<a id="sec-13"></a>

## ۵. ناحیه دانشجو

همه routeها نیازمند ورودند و کاربر از کوکی گرفته می‌شود.

| Route | محتوا |
|---|---|
| `GET /Profile` | داشبورد: هویت، اطلاعات تماس و تاریخ عضویت |
| `GET /Profile/Edit`، `POST /Profile/Edit` | نام/ایمیل، تاریخ تولد شمسی، جنسیت و آپلود/حذف آواتار |
| `GET /Profile/Courses?page=` | دوره‌های خریداری‌شده با پیشرفت، ۶ در صفحه |
| `GET /Profile/Favorites?page=` | علاقه‌مندی‌ها، ۶ در صفحه؛ حذف باعث رندر صفحه ۱ می‌شود |
| `GET /Profile/Payments` | تاریخچه پرداخت سفارش‌های حساب |
| `GET /Profile/Invoices` | فاکتورهای صادرشده |
| `GET /Profile/Invoice/{id}` | جزئیات فاکتور؛ شناسه حساب دیگر 404 می‌دهد |
| `GET /Profile/InvoicePdf/{id}` | PDF از snapshot ذخیره‌شده؛ همان قاعده مالکیت |
| `POST /Profile/RemoveFavorite` | حذف علاقه‌مندی |

آپلود آواتار از همان pipeline معتبر تصویر مدیریت عبور می‌کند: بررسی امضا/دیکد، سقف حجم، نام تولیدشده در سرور و پاک‌سازی فایل قبلی.

<a id="sec-14"></a>

### ۵.۱ پخش و پیشرفت

- پخش‌کننده دوره `/media/episodes/{id}/video` را صدا می‌زند. دسترسی وقتی داده می‌شود که اپیزود پیش‌نمایش رایگان باشد، کاربر مالک دوره باشد (`UserCourse`) یا `course.view` داشته باشد (پیش‌نمایش کارکنان).
- URL ویدیوی خارجی به‌صورت http(s) مطلق اعتبارسنجی و سپس redirect می‌شود؛ ویدیوی ذخیره‌شده با پشتیبانی range استریم می‌شود.
- پخش‌کننده `/courses/{courseId}/progress` را با فرم (`episodeId`، `positionSeconds`) و antiforgery می‌فرستد؛ مقدار به ۰…۸۶۴۰۰ محدود می‌شود.
- `UserEpisodeProgress` آخرین موقعیت و وضعیت را نگه می‌دارد. تکمیل با `Learning:EpisodeCompletionThreshold` (پیش‌فرض ۰٫۹ مدت) تعیین می‌شود.

<a id="sec-15"></a>

## ۶. دیدگاه‌ها و علاقه‌مندی

- هر دیدگاه دقیقاً به یکی از دوره یا مقاله وصل است و اختیاراً پاسخ به دیدگاه دیگری روی همان هدف است.
- نویسنده از کوکی می‌آید؛ هندلر هنگام حذف مالکیت را دوباره بررسی می‌کند، پس شناسه دستکاری‌شده نمی‌تواند دیدگاه دیگری را حذف کند.
- مدیریت فقط خواندن/حذف است (`comment.view`، `comment.delete`) و به یک دوره یا مقاله محدود می‌شود.
- علاقه‌مندی به‌ازای (کاربر، دوره) یکتاست؛ افزودن دوباره یا حذف لینک ناموجود از نظر کنترلر «وضعیت مطلوب» است.

<a id="sec-16"></a>

## ۷. Pipeline مدیا

| مرحله | قاعده |
|---|---|
| آپلود | تصویر: بررسی امضا/دیکد، نوع allowlist، سقف حجم (`FileStorage:MaxFileSizeBytes`، ۱۰MB)، نام تولیدشده در سرور، حذف فایل قبلی هنگام جایگزینی |
| ویدیو | فقط MP4، مدت از خود فایل (حداکثر ۲۴ ساعت)، سقف ۵۰۰MB، ذخیره در `wwwroot/uploads/media/videos` (هرگز استاتیک سرو نمی‌شود) |
| پیوست | allowlist پسوند (pdf، zip، rar، 7z، office، txt، mp3)، ۱۰۰MB هر فایل، حداکثر ۱۰ در هر اپیزود |
| سرو | فقط `/media/...` و بعد از مجوز؛ `Cache-Control: private, no-store`، `nosniff`، `CORP: same-origin`؛ range فعال |
| دسترسی مستقیم | pipeline برای هر مسیر زیر `/uploads/media` مقدار 404 می‌دهد |
| حذف | حذف ویدیو/پیوست فایل را از طریق storage adapter پاک می‌کند؛ ردیف حذف نرم‌شده فقط جایی که restore پشتیبانی شود فایل را نگه می‌دارد |

<a id="sec-17"></a>

## ۸. پنل مدیریت

آدرس پایه: `/Admin`. هر صفحه از طریق Convention ناحیه به `dashboard.view` نیاز دارد.

| بخش | Route | مجوزهای کلیدی |
|---|---|---|
| داشبورد | `/Admin/Home/Index` | dashboard.view |
| جستجوی سراسری | `GET /Admin/Home/Index?handler=GlobalSearch&q=&categories=` | dashboard.view + کلید view هر ماژول جستجوشده |
| گزارش فروش | `/Admin/Commerce/SalesReport` | dashboard.view |
| سلامت سیستم | `/Admin/SystemHealth` | dashboard.view |
| دوره‌ها | `/Admin/Catalog/Courses` (+ `?handler=Rows/Fields/FormOptions/Details/Create/Update/UploadImage/Delete`)، `/Admin/Catalog/Courses/Trash` | course.view برای صفحه؛ create/edit/delete در هر هندلر |
| دسته‌بندی‌ها | `/Admin/Catalog/Categories` (+ Trash) | category.* |
| سرفصل‌ها | `/Admin/Catalog/Courses/CourseSections?courseId=` | course.view/edit |
| اپیزودها | `/Admin/Catalog/Courses/Episodes?courseId=&sectionId=` | course.view/edit |
| پیوست اپیزود | `/Admin/Catalog/Courses/Episodes/EpisodeAttachments?...` | course.view/edit |
| سوالات دوره | `/Admin/Catalog/Courses/CourseFaqs?courseId=` | course.view/edit |
| دیدگاه دوره | `/Admin/Catalog/Courses/Comments` (+ `/Trash`) | comment.view/delete |
| کاربران | `/Admin/Users` | user.view + create/edit |
| مدرسان | `/Admin/InstructorProfile`، `/Admin/InstructorProfile/Details` | user.view/edit |
| نقش‌ها | `/Admin/Authorization/Roles` (+ Trash) | role.view + manage |
| سفارش/پرداخت/فاکتور | `/Admin/Commerce/Orders`، `/Payments`، `/Invoices` | order.view / payment.view / invoice.view |
| کد تخفیف | `/Admin/Commerce/Coupons` (+ Trash) | coupon.* |
| مقاله/دسته مقاله | `/Admin/Blog/BlogPosts` (+ Trash)، `/Admin/Blog/BlogPosts/Comments` (+ Trash)، `/Admin/Blog/BlogCategories` (+ Trash) | blog.* / blogcategory.* |
| سوالات سایت | `/Admin/Content/Faqs` (+ Trash) | faq.* |
| تنظیمات سایت | `/Admin/SiteSettings/General`، `/Home`، `/Seo`، `/Contact` | setting.view/edit |
| تیکت‌های پشتیبانی | `/Admin/Support/Tickets` (+ Trash)، `/Admin/Support/Tickets/Details?id=` | ticket.view؛ پاسخ/اولویت/ارجاع/بستن با ticket.reply؛ حذف با ticket.delete |
| دپارتمان‌ها و موضوعات | `/Admin/Support/Departments` (+ Trash)، `/Admin/Support/Departments/Topics?departmentId=` (+ Trash) | ticket.department.manage |
| خطاها | `/Admin/Error`، `/Admin/StatusCode` | dashboard.view |

<a id="sec-18"></a>

### ۸.۱ توالی استاندارد CRUD

1. صفحه scaffold را لود می‌کند؛ بدنه جدول جداگانه با `?handler=Rows` و `DataTableFilter` + `filters` عمومی (صفحه‌بندی/مرتب‌سازی/جستجوی سمت سرور) گرفته می‌شود.
2. `?handler=Fields` فیلدهای قابل فیلتر و عملگرها را می‌دهد؛ `?handler=FormOptions`/`Options` داده select را.
3. modal ساخت/ویرایش به `?handler=Create|Update` (اغلب multipart برای تصویر) post می‌کند.
4. حذف به `?handler=Delete` می‌رود → حذف نرم (`MarkDeleted`) → ردیف از لیست عادی خارج می‌شود.
5. صفحه Trash ردیف‌های `IgnoreQueryFilters()` را لیست می‌کند؛ restore مهرها را پاک می‌کند؛ purge در ماژول‌هایی که expose کرده‌اند حذف فیزیکی است.
6. هر هندلر پاکت تخت `{isSuccess, message}` (یا `{isSuccess, data}` برای خواندن) برمی‌گرداند؛ کلید ردشده HTTP 403 با همان پاکت می‌دهد.

<a id="sec-19"></a>

### ۸.۲ ترتیب نمایش

سرفصل‌ها، اپیزودها، سوالات، دسته‌ها، دسته/مقاله‌ها، پیوست‌ها و دپارتمان/موضوع‌های پشتیبانی `DisplayOrder` صریح دارند. هندلر reorder لیست ردیف‌ها را می‌گیرد و وزن‌ها را بازنویسی می‌کند؛ interceptor عمداً برای تغییر فقط-DisplayOrder مقدار `UpdatedAt/By` را نمی‌زند.

<a id="sec-20"></a>

### ۸.۳ چرخه عمر دوره

`Create/Update` شکل slug، قیمت > ۰ (null = رایگان)، قواعد تخفیف (درصد ۰–۱۰۰؛ ثابت ≤ قیمت؛ ثابت نیازمند قیمت) و وضعیت نمایش را اعتبارسنجی می‌کند. روابط به‌صورت مجموعه‌ای جایگزین می‌شوند (`ReplaceCategories`، `ReplaceInstructors`). تصویر کاور intent جداگانه دارد: اول ذخیره، بعد به ردیف وصل می‌شود؛ جایگزینی فایل قبلی را حذف می‌کند.

<a id="sec-21"></a>

### ۸.۴ تغییرناپذیری فاکتور

فاکتور در پنل عمداً فقط‌خواندنی است: هیچ هندلر create/update/delete وجود ندارد، فقط list/detail/PDF. موجودیت snapshot مشتری، کد تخفیف و مبالغ را در زمان صدور فریز می‌کند.

<a id="sec-22"></a>

## ۹. تنظیمات و رندر عمومی

ردیف‌های `SiteSetting` کلیدهای رشته‌ای در گروه‌های `General`، `SEO`، `Contact` و `Home` هستند. سیدر کاتالوگ پیش‌فرض کامل را می‌سازد؛ صفحات مدیریت هر بار یک گروه را ویرایش می‌کنند. `SiteContextService` snapshot حل‌شده را برای layout عمومی کش می‌کند (عنوان، لوگو، فاوآیکون، فوتر، اطلاعات تماس، متن Hero و بخش‌های خانه، متاتگ‌ها). تنظیمات تصویری از همان pipeline تصویر ذخیره می‌شوند.

<a id="sec-23"></a>

## ۱۰. جستجو

- Autocomplete عمومی: فقط دوره و مقاله منتشرشده، سقف ۵ در هر بخش یا ۶ در یک scope؛ URL و تاریخ شمسی در کنترلر hydrate می‌شوند.
- جستجوی هدر پنل: دسته‌ها با مجوز فراخواننده اشتراک گرفته می‌شوند (`course.view`، `user.view`، `order.view`، `invoice.view`، `coupon.view`، `blog.view`) و هر نتیجه با پارامترهای filter و `open` به صفحه هدف لینک می‌شود.

<a id="sec-24"></a>

## ۱۱. مدیریت خطا

- 404/403/500 عمومی به‌صورت صفحه واقعی re-execute می‌شوند؛ 401 به‌صورت 404 رندر می‌شود تا وجود آدرس تأیید نشود.
- خطاهای پنل به `/Admin/Error` یا `/Admin/StatusCode` re-execute می‌شوند و status اصلی حفظ می‌شود.
- خطای اعتبارسنجی به‌صورت پیام خوانا از `Error` تجمیعی برمی‌گردد؛ جزئیات در لاگ می‌ماند.
- خطای مدیا به 401/403/404/500 map می‌شود بدون افشای مسیر ذخیره‌سازی.

<a id="sec-45"></a>

## ۱۲. تیکت‌های پشتیبانی

### ۱۲.۱ مسیر مشتری

| مرحله | درخواست | رفتار |
|---|---|---|
| ۱ | `GET /profile/tickets?status=&page=` | فقط تیکت‌های کاربر جاری، ۱۰ ردیف در صفحه، فیلتر وضعیت و شمارش تیکت‌های `Answered` برای نشان |
| ۲ | `GET /profile/tickets/new` | دپارتمان‌های فعالی که حداقل یک موضوع فعال دارند، همراه موضوع‌هایشان |
| ۳ | `POST /profile/tickets/new` | دپارتمان/موضوع فعال و تعلق موضوع به دپارتمان چک می‌شود؛ `Ticket.Create` تیکت را با پیام اول و وضعیت `Open` می‌سازد؛ سپس اعلان SignalR و هدایت به صفحه گفتگو |
| ۴ | `GET /profile/tickets/{id:guid}` | مالکیت تیکت بررسی می‌شود؛ تیکت کاربر دیگر ۴۰۴ می‌دهد. گفتگو، پیوست‌ها و راهنمای مهلت بازگشایی رندر می‌شود |
| ۵ | `POST /profile/tickets/{id:guid}/reply` | متن الزامی است؛ تیکت `Answered` به `CustomerReplied` می‌رود؛ تیکت بسته تا ۷ روز خودکار باز می‌شود و بعد از آن خطای «انقضای مهلت بازگشایی» برمی‌گردد |
| ۶ | `POST /profile/tickets/{id:guid}/close` | تیکت با `ClosedAt`/`ClosedBy` بسته می‌شود |

هر پیام حداکثر ۳ پیوست تا ۵ مگابایت می‌پذیرد (jpeg/png/webp/pdf). فایل با `IAttachmentStorageService` ذخیره و فقط از `/media/support/{attachmentId}` پس از تأیید مالکیت یا `ticket.view` سرو می‌شود.

### ۱۲.۲ مسیر کارشناس

1. `/Admin/Support/Tickets` صف را با جدول سمت سرور، انتخابگر فیلتر جنریک، میان‌برهای وضعیت و نشان «تیکت‌های منتظر پاسخ» نشان می‌دهد (`ticket.view`).
2. صفحه جزئیات پاسخ کارشناس (`ticket.reply`) را می‌فرستد و تیکت `Answered` می‌شود؛ اولویت را می‌توان دستی عوض کرد.
3. ارجاع دپارتمان/موضوع فقط به دپارتمان و موضوع فعال و هم‌خانواده مجاز است؛ یک پیام سیستمی در خط زمانی ثبت می‌شود و وضعیت تغییر نمی‌کند.
4. بستن تیکت `ClosedAt`/`ClosedBy` را ست می‌کند؛ حذف نرم (`ticket.delete`) تیکت را به سطل زباله با restore و purge می‌برد و purge فایل‌های پیوست را هم پاک می‌کند.
5. دپارتمان/موضوع با تیکت باز حذف نمی‌شود؛ پیکربندی آن‌ها فقط با `ticket.department.manage` است.

### ۱۲.۳ به‌روزرسانی زنده

کلاینت‌ها به hub احراز هویت‌شده `/hubs/support` وصل می‌شوند. مشتری با `JoinTicketThread` (پس از تأیید مالکیت) و کارشناس با `?role=staff` و مجوز `ticket.view` به گروه تیکت می‌پیوندد. رویدادها: `TicketMessageReceived`، `TicketStateChanged`، `SupportInboxUpdated`، `CustomerTicketBadgeUpdated` و `SupportStaffBadgeUpdated`. اعلان فقط بعد از commit ارسال می‌شود؛ خطای ارسال فقط لاگ می‌شود.

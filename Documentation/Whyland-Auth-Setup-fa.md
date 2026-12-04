# وایلند — احراز هویت و راه‌اندازی ورود با گوگل

> هر سه مسیر ورود (OTP پیامکی، رمز عبور و گوگل)، ساخت حساب، بازیابی، نقش/مجوز و تنظیمات دقیق Google Cloud که این کد انتظار دارد.

<!-- toc:start -->
## فهرست مطالب

- [۱. اجزای احراز هویت](#sec-1)
- [۲. فعال‌سازی ورود با گوگل](#sec-2)
  - [۲.۱ ساخت OAuth client](#sec-3)
  - [۲.۲ قرار دادن کلیدها](#sec-4)
  - [۲.۳ جزئیات اختیاری پروفایل](#sec-5)
  - [۲.۴ آنچه هندلر OAuth درخواست می‌کند](#sec-6)
- [۳. فلوی ورود گوگل](#sec-7)
- [۴. فلوی OTP پیامکی](#sec-8)
- [۵. فلوی رمز عبور](#sec-9)
  - [۵.۱ ورود](#sec-10)
  - [۵.۲ اولین رمز](#sec-11)
  - [۵.۳ تغییر رمز](#sec-12)
  - [۵.۴ فراموشی رمز](#sec-13)
- [۶. حساب‌های سیدشده](#sec-14)
- [۷. نقش‌ها و مجوزها](#sec-15)
  - [۷.۱ نقش‌های سیدشده](#sec-16)
  - [۷.۲ کلیدهای مجوز](#sec-17)
  - [۷.۳ نحوه مجوزدهی یک درخواست](#sec-18)
  - [۷.۴ مدیریت دسترسی در پنل](#sec-19)
- [۸. چک‌لیست امنیتی استقرار](#sec-20)
- [۹. عیب‌یابی](#sec-21)

---

<!-- toc:end -->

<a id="sec-1"></a>

## ۱. اجزای احراز هویت

| موضوع | پیاده‌سازی |
|---|---|
| نشست | احراز هویت کوکی با scheme پیش‌فرض `Cookies`؛ مسیر ورود `/Account/Login` و access denied `/Account/AccessDenied` |
| عمر نشست | ۷ روز، کشویی؛ `HttpOnly`؛ `SameSite=Lax`؛ `Secure` فقط خارج از Development |
| Claimها | `NameIdentifier` = GUID کاربر، `Name` = نام کامل، یک claim `permissions` به‌ازای هر کلید مؤثر و `permissionsCheckedAt` |
| تازه‌سازی مجوز | `PermissionClaimRefresh` اگر مهر زمانی قدیمی‌تر از ۱ دقیقه باشد کلیدها را دوباره می‌خواند؛ خطای خواندن، claimهای فعلی را نگه می‌دارد |
| مجوزدهی | سیاست پویا: هر کلید مجوز یک نام policy است (`PermissionPolicyProvider`)؛ `AdminPanelAccess` نیازمند `dashboard.view` |
| ارائه‌دهنده خارجی | هندلر OAuth سفارشی `Google` + scheme کوکی موقت `Whyland.External` (۱۰ دقیقه) |
| ذخیره رمز | هش BCrypt؛ حساب‌های ساخته‌شده با OTP/گوگل ممکن است هش نداشته باشند |
| ذخیره OTP | فقط هش، با انقضا، سقف تلاش و cooldown ارسال مجدد |
| محدودیت نرخ | کل `AccountController` و `PasswordController` بودجه `auth` را share می‌کنند (۲۰ درخواست / ۶۰ ثانیه به‌ازای کاربر یا IP) |

<a id="sec-2"></a>

## ۲. فعال‌سازی ورود با گوگل

گوگل فقط وقتی ثبت می‌شود که **هر دو** `Auth:GoogleClientId` و `Auth:GoogleClientSecret` غیرخالی باشند. در غیر این صورت دکمه گوگل رندر نمی‌شود و استارتاپ یک هشدار اطلاعاتی می‌دهد. این یک حالت پشتیبانی‌شده است، نه خطا.

<a id="sec-3"></a>

### ۲.۱ ساخت OAuth client

1. به <https://console.cloud.google.com/apis/credentials> بروید.
2. **Create credentials → OAuth client ID → Web application**.
3. Redirect URIهای مجاز را مطابق نحوه اجرا اضافه کنید:

| نحوه اجرا | Redirect URI |
|---|---|
| Docker Compose (`http://localhost:5000`) | `http://localhost:5000/signin-google` |
| `dotnet run` پروفایل http (`:5182`) | `http://localhost:5182/signin-google` |
| `dotnet run` پروفایل https (`:7010`) | `https://localhost:7010/signin-google` |
| compose دیباگ (`:5182`) | `http://localhost:5182/signin-google` |

مسیر callback در کد ثابت است: `options.CallbackPath = "/signin-google"`.

4. صفحه رضایت (OAuth consent screen) را Publish کنید. در حالت **Testing** فقط کاربران تست فهرست‌شده می‌توانند وارد شوند؛ همه حساب‌های گوگلی که تست می‌کنید را اضافه کنید.

<a id="sec-4"></a>

### ۲.۲ قرار دادن کلیدها

Docker Compose (هر دو فایل این‌ها را می‌خوانند):

```dotenv
WHYLAND_GOOGLE_CLIENT_ID=....apps.googleusercontent.com
WHYLAND_GOOGLE_CLIENT_SECRET=...
```

اجرای محلی — user-secrets (پیشنهادی):

```bash
cd src/Whyland.Web
dotnet user-secrets set "Auth:GoogleClientId" "<id>"
dotnet user-secrets set "Auth:GoogleClientSecret" "<secret>"
```

یا متغیر محیطی:

```bash
export Auth__GoogleClientId="<id>"
export Auth__GoogleClientSecret="<secret>"
```

هیچ‌کدام را کامیت نکنید.

<a id="sec-5"></a>

### ۲.۳ جزئیات اختیاری پروفایل

`Auth:GoogleReadPersonalDetails=true` دو scope محدود
(`user.birthday.read`، `user.gender.read`) اضافه می‌کند و
`https://people.googleapis.com/v1/people/me?personFields=birthdays,genders` را صدا می‌زند.
با فعال بودن، اولین ورود گوگل می‌تواند `UserProfile.BirthDate` و `Gender` را پر کند. اگر scopeها داده نشوند، ورود با نام، ایمیل و تصویر انجام می‌شود.

<a id="sec-6"></a>

### ۲.۴ آنچه هندلر OAuth درخواست می‌کند

Scopeها: `openid`، `email`، `profile` (+ دو scope اختیاری).
Endpointها:

- Authorization: `https://accounts.google.com/o/oauth2/v2/auth`
- Token: `https://oauth2.googleapis.com/token`
- UserInfo: `https://openidconnect.googleapis.com/v1/userinfo`

چون هندلر OAuth در .NET 10 دیگر خودش user-info را صدا نمی‌زند، `OnCreatingTicket` پروفایل را با backchannel همان هندلر می‌گیرد و سپس mappingها (`sub`، `email`، `given_name`، `family_name`، `picture`، `email_verified`) را اجرا می‌کند. اگر پروفایل خوانده نشود، identity خالی می‌ماند و callback ورود را رد می‌کند (fail closed).

<a id="sec-7"></a>

## ۳. فلوی ورود گوگل

```
GET  /Account/ExternalChallenge?provider=Google
  → Challenge("Google") با RedirectUri=/Account/ExternalCallback
  → رضایت گوگل + redirect به /signin-google
  → principal موقت در کوکی "whyland.external" (۱۰ دقیقه)
GET  /Account/ExternalCallback
  → خواندن و sign-out کردن scheme موقت
  → ساخت ExternalIdentityDto (provider، subject، email، email_verified، نام‌ها، تصویر، تولد، جنسیت)
  → ExternalLoginCallbackCommand
```

تشخیص حساب در `ExternalLoginCallbackCommandHandler`:

1. **لینک قبلی ارائه‌دهنده** (`Provider` + `ProviderKey`): کاربر را می‌خواند؛ اگر نباشد یا غیرفعال باشد رد می‌کند.
2. **لینک نیست، اما ایمیل تأییدشده به حسابی تعلق دارد**: یک `ExternalLogin` جدید به همان حساب وصل می‌شود؛ شماره، رمز، نقش‌ها و انتخاب‌های پروفایل حفظ می‌شوند.
3. **هیچ تطابقی نیست**: حساب جدید بدون شماره و بدون رمز با نام‌های ارائه‌دهنده (یا بخش محلی ایمیل اگر نام داده نشده) ساخته و نقش `User` داده می‌شود.
4. **همگام‌سازی پروفایل**: تصویر ارائه‌دهنده یک‌بار دانلود و با همان pipeline تصویر در سرور ذخیره می‌شود. فقط آواتار خالی را پر می‌کند. `UserProfile.AvatarIsUserChoice` از آواتار آپلودی یا عمداً حذف‌شده محافظت می‌کند. تولد/جنسیت فقط فیلدهای خالی را پر می‌کنند.
5. کوکی ورود با کلیدهای مجوز مؤثر صادر می‌شود.

ایمیل تأییدنشده هرگز برای وصل کردن هویت گوگل به حساب موجود استفاده نمی‌شود. حساب غیرفعال در همه مسیرها رد می‌شود.

<a id="sec-8"></a>

## ۴. فلوی OTP پیامکی

```
POST /Account/SendCode          { phoneNumber }
POST /Account/VerifyCode        { phoneNumber, code }
POST /Account/CompleteRegistration { ticket, firstName, lastName, password? }
```

- شماره‌ها به `09xxxxxxxxx` نرمال می‌شوند (ارقام فارسی/عربی پذیرفته می‌شود).
- کد ۶ رقمی، اعتبار ۲ دقیقه، ۵ تلاش و cooldown ارسال ۶۰ ثانیه (بخش `Auth`).
- کد فقط به‌صورت هش BCrypt ذخیره و پس از موفقیت یا اتمام تلاش‌ها سوزانده می‌شود.
- حساب فعال موجود → کوکی صادر می‌شود. شماره جدید → یک `RegistrationTicket` یک‌بارمصرف و کوتاه‌عمر (در حافظه) برمی‌گردد؛ مرحله ۳ آن را مصرف و حساب را می‌سازد.
- تیکت **تنها** مدرک مالکیت شماره است؛ سمت سرور اعتبارسنجی و یک‌بار مصرف می‌شود.
- کد ناشناخته، استفاده‌شده، منقضی یا تلاش‌تمام همه یک خطای عمومی می‌دهند تا enumeration ممکن نباشد.
- سه endpoint JSON به Origin/Referer هم‌مبدأ نیاز دارند؛ درخواست بدون هیچ‌کدام با 403 رد می‌شود.

<a id="sec-9"></a>

## ۵. فلوی رمز عبور

<a id="sec-10"></a>

### ۵.۱ ورود

`POST /Account/LoginWithPassword` → شماره + رمز. خطای عمومی برای شماره ناشناخته، نبود هش، رمز اشتباه و حساب غیرفعال. بعد از ۵ خطای پیاپی، ورود با رمز ۱۵ دقیقه قفل می‌شود (`Auth:PasswordMaxFailedAttempts`، `PasswordLockoutMinutes`). ورود موفق `LastLoginAt` را ثبت و شمارنده‌ها را صفر می‌کند.

<a id="sec-11"></a>

### ۵.۲ اولین رمز

`GET/POST /Password/SetPassword` (وارد شده). اگر حساب شماره نداشته باشد (معمولاً حساب گوگل)، صفحه ابتدا شماره و کد پیامکی می‌خواهد (`SendPhoneCode` / `VerifyPhoneCode`) و سپس رمز را ذخیره می‌کند. شناسه کاربر همیشه از کوکی می‌آید.

<a id="sec-12"></a>

### ۵.۳ تغییر رمز

`GET/POST /Password/Change` (وارد شده و دارای هش): رمز فعلی + رمز جدید.

<a id="sec-13"></a>

### ۵.۴ فراموشی رمز

`GET/POST /Password/Forgot` کد بازیابی را می‌فرستد و پاسخش **وجود یا نبود حساب را افشا نمی‌کند**. `POST /Password/ForgotConfirm` کد را تأیید و رمز جدید را در همان مرحله ذخیره می‌کند. Purpose کد `OtpPurpose.PasswordReset` است، پس کد ورود در اینجا قابل استفاده نیست.

<a id="sec-14"></a>

## ۶. حساب‌های سیدشده

سیدر زیرساخت یک سوپرادمین از configuration می‌سازد:

| تنظیم | پیش‌فرض |
|---|---|
| `Admin:PhoneNumber` | `09120000000` |
| `Admin:Email` | `admin@whyland.local` (فقط تماس؛ هرگز برای ورود استفاده نمی‌شود) |
| `Admin:FirstName` / `LastName` | `Whyland` / `Admin` |
| `Admin:Password` | `Whyland@1234` — فقط هنگام ساخت حساب |

اگر شماره خالی باشد، به حساب دیگری تعلق داشته باشد یا نام‌ها قواعد موجودیت را نقض کنند، ادمین ساخته نمی‌شود و هشدار لاگ می‌شود. رمز ادمین موجود هرگز بازنویسی نمی‌شود. ورود با رمز **فقط با شماره** است، بنابراین نبود شماره یعنی حساب قابل استفاده نیست.

<a id="sec-15"></a>

## ۷. نقش‌ها و مجوزها

<a id="sec-16"></a>

### ۷.۱ نقش‌های سیدشده

| نقش | هدف | مجوزهای سیدشده |
|---|---|---|
| `SuperAdmin` | تعمیر پنل؛ همه مجوزها. از صفحه کاربران قابل غیرفعال‌سازی نیست. | همه |
| `Admin` | کاتالوگ، محتوا، حساب‌ها و فروش را می‌گرداند اما مجوز پخش نمی‌کند. | داشبورد، CRUD دوره/دسته، CRUD کاربر، مشاهده سفارش/پرداخت/فاکتور، CRUD کد تخفیف، CRUD مقاله/دسته مقاله، CRUD سوال متداول سایت، مشاهده/حذف دیدگاه، مشاهده/ویرایش تنظیمات |
| `Instructor` | دوره می‌نویسد و کاتالوگ را می‌خواند. | داشبورد، مشاهده/ایجاد/ویرایش دوره، مشاهده دسته |
| `User` | هر حساب هنگام ساخت آن را می‌گیرد. | بدون مجوز مدیریتی |

<a id="sec-17"></a>

### ۷.۲ کلیدهای مجوز

`dashboard.view`، `course.view|create|edit|delete`، `category.*`، `user.*`، `role.*`، `permission.*`، `order.view`، `payment.view`، `invoice.view`، `coupon.*`، `blog.*`، `blogcategory.*`، `faq.*`، `comment.view|delete`، `setting.view|edit`.

<a id="sec-18"></a>

### ۷.۳ نحوه مجوزدهی یک درخواست

1. principal کوکی claimهای مجوز را دارد.
2. `AdminPanelAccess` برای همه صفحات ناحیه مدیریت `dashboard.view` را بررسی می‌کند.
3. `[HasPermission("...")]` روی page model همان کلید را می‌خواهد.
4. هر هندلر نوشتن `DenyUnlessAsync(Permissions.X.Create/Edit/Delete)` را صدا می‌زند و JSON 403 قابل نمایش در modal برمی‌گرداند.
5. endpointهای مدیا خودشان `course.view` (پیش‌نمایش کارکنان) را دوباره بررسی می‌کنند و به gate ناحیه مدیریت تکیه نمی‌کنند.
6. claimهای مجوز حداکثر هر یک دقیقه تازه می‌شوند؛ تغییر نقش بدون ورود مجدد اثر می‌کند.

<a id="sec-19"></a>

### ۷.۴ مدیریت دسترسی در پنل

- `/Admin/Authorization/Roles` نقش‌های غیرسیستمی می‌سازد/تغییر نام می‌دهد/حذف می‌کند و کلیدهای مجوز را تخصیص می‌دهد.
- `/Admin/Users` حساب می‌سازد، اطلاعات را ویرایش می‌کند، نقش می‌دهد و وضعیت فعال را تغییر می‌دهد. نقش‌های سیستمی قابل تغییر نام یا حذف نیستند.
- حذف نقش یا حساب، حذف نرم است؛ صفحات سطل زباله در ماژول‌های پیاده‌سازی‌شده restore/purge دارند.

<a id="sec-20"></a>

## ۸. چک‌لیست امنیتی استقرار

- [ ] رمز ادمین سیدشده را فوراً عوض کنید.
- [ ] `Auth:GoogleClientId` / `Secret` را از secret store بدهید، نه JSON.
- [ ] خارج از Development پشت HTTPS اجرا کنید؛ کوکی `Secure` می‌شود.
- [ ] `WHYLAND_POSTGRES_PASSWORD`، `WHYLAND_SMS_API_KEY`، رمز پنل SMS و رمز Grafana را غیرپیش‌فرض بگذارید.
- [ ] `Auth:GoogleReadPersonalDetails` را تا تأیید consent screen برای آن scopeها روشن نکنید.
- [ ] `/metrics` و Grafana/Loki/Tempo/Prometheus را به شبکه مطمئن محدود کنید (compose از قبل روی `127.0.0.1` است).
- [ ] علاوه بر محدودیت نرخ درون‌پروسه، محدودیت reverse proxy هم بگذارید.

<a id="sec-21"></a>

## ۹. عیب‌یابی

| نشانه | بررسی |
|---|---|
| `redirect_uri_mismatch` | URI در Google Cloud باید دقیقاً scheme/host/port + `/signin-google` باشد. |
| دکمه گوگل نیست | هم client id و هم secret باید ست باشند؛ بعد از تغییر configuration ری‌استارت کنید. |
| callback با هشدار به `/Account/Login` برمی‌گردد | کوکی موقت خارجی منقضی (۱۰ دقیقه) یا بلاک شده یا فراخوانی user-info شکست خورده. خطای «External sign-in ticket could not be read» را ببینید. |
| «External principal carried no subject id» | UserInfo در دسترس نیست یا `sub` ندارد؛ دسترسی HTTPS خروجی را بررسی کنید. |
| حساب گوگل وارد می‌شود اما دسترسی مدیریت ندارد | به‌عنوان `User` معمولی ساخته شده؛ در `/Admin/Users` نقش بدهید. |
| ورود با رمز برای حساب ساخته‌شده با گوگل خطا می‌دهد | آن حساب هش رمز ندارد؛ از گوگل استفاده کنید یا از `/Password/SetPassword` رمز بگذارید. |
| ادمین قفل شده | تا پایان بازه lockout صبر کنید یا `LockoutUntilUtc`/`FailedLoginAttempts` را در دیتابیس پاک کنید؛ سوپرادمین سیدشده از قفل مستثنی نیست. |
| پیامک OTP نمی‌آید | سلامت سرویس SMS و تطابق `SmsProvider:ApiKey` با `SmsService:ApiKey` را بررسی کنید؛ stub توسعه فقط لاگ می‌کند. |

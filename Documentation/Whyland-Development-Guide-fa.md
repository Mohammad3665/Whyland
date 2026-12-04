# وایلند — راهنمای توسعه و بهره‌برداری

> هر چیزی که یک توسعه‌دهنده یا اپراتور تازه برای اجرای این مخزن لازم دارد: پیش‌نیازها، تنظیمات، توپولوژی داکر، مایگریشن، سیدینگ، دسترسی مدیریت، مشاهده‌پذیری، بررسی‌ها و خطاهای رایج.

<!-- toc:start -->
## فهرست مطالب

- [۱. پیش‌نیازها](#sec-1)
- [۲. فایل‌های تنظیمات](#sec-2)
  - [۲.۱ مرجع تنظیمات](#config-ref)
- [۳. اجرای کل استک با داکر](#sec-3)
  - [۳.۱ سرویس‌ها، پورت‌ها و health](#sec-4)
  - [۳.۲ تنظیمات کانتینر وب](#sec-5)
  - [۳.۳ compose دیباگ](#sec-6)
- [۴. اجرای محلی با `dotnet run`](#sec-7)
  - [۴.۱ فقط زیرساخت](#sec-8)
  - [۴.۲ اپ وب](#sec-9)
  - [۴.۳ سرویس SMS](#sec-10)
- [۵. پایگاه‌داده](#sec-11)
  - [۵.۱ مایگریشن‌ها](#sec-12)
  - [۵.۲ ریست](#sec-13)
- [۶. اولین ورود](#sec-14)
  - [۶.۱ سید SQL اختیاری](#sec-15)
- [۷. ورود با گوگل](#sec-16)
- [۸. دارایی‌های فرانت‌اند](#sec-17)
- [۹. مشاهده‌پذیری](#sec-18)
- [۱۰. build، فرمت و بررسی‌ها](#sec-19)
- [۱۱. عیب‌یابی](#sec-20)
- [۱۲. ساختار مخزن](#sec-21)

---

<!-- toc:end -->

<a id="sec-1"></a>

## ۱. پیش‌نیازها

| ابزار | نسخه / توضیح |
|---|---|
| .NET SDK | **10.0** (`net10.0`)؛ ایمیج‌های داکر از `mcr.microsoft.com/dotnet/sdk:10.0` و `aspnet:10.0` استفاده می‌کنند |
| Docker Desktop / Engine | با Compose v2 (برای PostgreSQL، Redis، SMS و مشاهده‌پذیری) |
| Node.js + npm | فقط برای تغییر استایل‌های Tailwind (اختیاری؛ CSS کامپایل‌شده در مخزن هست) |
| Git Bash | توسعه روی ویندوز انجام می‌شود؛ دستورهای زیر POSIX هستند |

ابزارهای محلی در `dotnet-tools.json` پین شده‌اند:

```bash
dotnet tool restore        # نصب csharpier 1.3.0 و dotnet-ef 10.0.13
```

<a id="sec-2"></a>

## ۲. فایل‌های تنظیمات

| فایل | کاربرد |
|---|---|
| `.env.example` | قالب `.env`؛ همه secretهایی که compose از آن interpolate می‌کند مستند شده است. |
| `.env` | **کامیت نمی‌شود.** مقادیر واقعی محلی (`WHYLAND_POSTGRES_PASSWORD`، کلیدهای SMS، رمز Grafana و کلیدهای اختیاری Google). |
| `src/Whyland.Web/appsettings.json` | پیش‌فرض‌های شبیه production: connection string، محدودیت‌های auth/OTP، حساب ادمین، سیدینگ، ذخیره‌سازی، پرداخت، Redis، محدودیت نرخ و Serilog. |
| `src/Whyland.Web/appsettings.Development.json` | بازنویسی‌های توسعه: Redis روی `localhost:6380`، ارائه‌دهنده پرداخت `Simulated`، متریک Prometheus روشن و لاگ کنسول + فایل روزانه. |
| `src/Whyland.Sms/appsettings.json` | شبیه‌ساز SMS: API key (پیش‌فرض خالی)، اطلاعات پنل و سقف نگهداری. |

secretها فقط در `.env`، user-secrets (برای هر دو پروژه وب تنظیم شده) یا متغیر محیطی نگه داشته می‌شوند — هرگز در JSON کامیت‌شده.

<a id="config-ref"></a>

### ۲.۱ مرجع تنظیمات

همه بخش‌هایی که اپ می‌خواند، با پیش‌فرض ارسالی (`appsettings.json`، بازنویسی Development داخل کروشه).

| بخش:کلید | پیش‌فرض | کاربرد |
|---|---|---|
| `ConnectionStrings:Postgres` | `Host=localhost;Port=5432;Database=whyland;Username=postgres;Password=postgres` | connection string Npgsql |
| `Sms:Provider` | `WhylandSms` | `WhylandSms` از provider HTTP استفاده می‌کند؛ هر مقدار دیگر stub لاگی |
| `Auth:OtpCodeLength` | `6` | تعداد رقم OTP |
| `Auth:OtpExpiryMinutes` | `2` | عمر OTP |
| `Auth:OtpMaxAttempts` | `5` | تلاش اشتباه تا سوزاندن کد |
| `Auth:OtpResendCooldownSeconds` | `60` | حداقل فاصله بین ارسال‌ها |
| `Auth:OtpSmsTemplateCode` | `SMS-OTP-001` | قالب ارسال کد |
| `Auth:PasswordMinLength` | `8` | سیاست رمز |
| `Auth:PasswordMaxFailedAttempts` | `5` | شکست تا قفل |
| `Auth:PasswordLockoutMinutes` | `15` | مدت قفل |
| `Auth:GoogleClientId` / `GoogleClientSecret` | خالی | گوگل فقط با هر دو مقدار فعال است |
| `Auth:GoogleReadPersonalDetails` | `false` | درخواست scope تولد/جنسیت و پر کردن فیلدهای خالی پروفایل |
| `Admin:PhoneNumber` | `09120000000` | شماره ورود سوپرادمین |
| `Admin:Email` | `admin@whyland.local` | فقط ایمیل تماس |
| `Admin:FirstName` / `LastName` | `Whyland` / `Admin` | نام نمایشی |
| `Admin:Password` | `Whyland@1234` | فقط هنگام ساخت حساب |
| `DataSeeding:Enabled` | `true` | اجرای سیدر JSON |
| `DataSeeding:JsonFilePath` | `Persistence/Seeders/Data/seed-data.json` | مسیر دیتاست (content root، سپس base directory) |
| `FileStorage:RootPath` | `wwwroot/uploads/images` | root تصاویر عمومی |
| `FileStorage:Areas` | `courses`، `instructors`، `blogs`، `profiles`، `content`، `settings` | زیرپوشه هر کاربرد تصویر |
| `FileStorage:MaxFileSizeBytes` | `10485760` (۱۰MB) | سقف آپلود تصویر |
| `EpisodeVideo:RootPath` / `VideoDirectory` | `wwwroot/uploads/media` / `videos` | ذخیره ویدیوی محافظت‌شده |
| `EpisodeVideo:MaxFileSizeBytes` | `524288000` (۵۰۰MB) | سقف ویدیو |
| `EpisodeVideo:MaxDurationSeconds` | `86400` | سقف مدت ۲۴ ساعت |
| `EpisodeAttachment:RootPath` / `AttachmentDirectory` | `wwwroot/uploads/media` / `files` | ذخیره پیوست محافظت‌شده |
| `EpisodeAttachment:MaxAttachmentSizeBytes` | `104857600` (۱۰۰MB) | سقف هر فایل |
| `EpisodeAttachment:MaxAttachmentsPerEpisode` | `10` | پیوست در هر اپیزود |
| `EpisodeAttachment:AllowedExtensions` | pdf، zip، rar، 7z، office، txt، mp3 | allowlist پسوند |
| `Learning:EpisodeCompletionThreshold` | `0.9` | سهم مدت که تماشاشده حساب می‌شود |
| `SmsProvider:BaseUrl` | `http://localhost:5090` | آدرس سرویس SMS |
| `SmsProvider:ApiKey` | `dev-only-sms-key` | ارسال به‌صورت `X-Sms-Api-Key` |
| `SmsProvider:TimeoutSeconds` | `15` | timeout HTTP |
| `Redis:ConnectionString` | `localhost:6379` (در Development `6380`) | سبد + cache |
| `Redis:InstanceName` | `whyland:` | پیشوند کلید cache |
| `Redis:DefaultExpirationMinutes` | `1440` | عمر پیش‌فرض cache |
| `RateLimiting:Auth` | `20 / 60s` | endpointهای ورود و رمز |
| `RateLimiting:Media` | `120 / 60s` | استریم/دانلود محافظت‌شده |
| `RateLimiting:Coupon` | `20 / 60s` | تلاش‌های کوپن |
| `Payment:Provider` | `ZarinPal` (در Development `Simulated`) | روش‌های checkout |
| `Payment:PendingOrderExpirationMinutes` | `30` | پنجره سفارش Pending |
| `Payment:ExpirationSweepIntervalSeconds` | `60` | فاصله worker انقضا |
| `Payment:ExpirationBatchSize` | `100` | حداکثر سفارش در هر batch |
| `Payment:SimulatorUrl` | `/Checkout/Simulate` | صفحه درگاه محلی |
| `Payment:Description` | `خرید دوره در وایلند` | توضیح درگاه |
| `ZarinPal:MerchantId` | GUID تمام‌صفر | merchant id ارائه‌دهنده (placeholder sandbox) |
| `ZarinPal:UseSandbox` | `true` | endpointهای sandbox یا production |
| `Observability:ServiceName` | `Whyland.Web` | نام سرویس در resource |
| `Observability:OtlpEndpoint` | خالی | مقصد OTLP gRPC؛ خالی = خاموش |
| `Observability:EnablePrometheus` | `false` (در Development `true`) | فعال کردن `/metrics` |
| `Observability:SlowRequestThresholdMs` | `1000` | هشدار درخواست کند |
| `Observability:SlowHandlerThresholdMs` | `500` | هشدار هندلر کند |
| `Observability:SlowDbQueryThresholdMs` | `250` | هشدار SQL کند |
| `Observability:SlowExternalCallThresholdMs` | `1000` | هشدار HTTP خروجی کند |
| `Serilog:MinimumLevel` / `WriteTo` | Information؛ Console (در Development `+ File`) | sinkهای لاگ ساختاریافته |
| `Logging:LogLevel` | Default Information، ASP.NET Warning | سطح لاگ framework |

<a id="sec-3"></a>

## ۳. اجرای کل استک با داکر

```bash
cp .env.example .env
# چهار مقدار الزامی را در .env بگذارید: WHYLAND_POSTGRES_PASSWORD،
# WHYLAND_SMS_API_KEY، WHYLAND_SMS_PANEL_PASSWORD و WHYLAND_GRAFANA_PASSWORD
docker compose up --build
```

<a id="sec-4"></a>

### ۳.۱ سرویس‌ها، پورت‌ها و health

| سرویس | ایمیج | آدرس میزبان | توضیح |
|---|---|---|---|
| `postgres` | `postgres:18-alpine` | `127.0.0.1:5433` → 5432 | دیتابیس `whyland`، کاربر `postgres`؛ volume نام‌دار `whyland-postgres-data`؛ healthcheck با `pg_isready`. |
| `redis` | `redis:8-alpine` | `127.0.0.1:6380` → 6379 | AOF روشن؛ healthcheck با `redis-cli ping`. |
| `whylandsms` | build از `src/Whyland.Sms/Dockerfile` | `127.0.0.1:5090` → 8080 | `ASPNETCORE_ENVIRONMENT=Development`؛ کلید API و پنل از `.env`. |
| `whylandweb` | build از `src/Whyland.Web/Dockerfile` | `127.0.0.1:5000` → 8080 | منتظر healthy شدن Postgres/Redis و start شدن SMS/Alloy؛ healthcheck روی `/health/ready`. |
| `loki` | `grafana/loki:3.4.2` | `127.0.0.1:3100` | ذخیره لاگ. |
| `alloy` | `grafana/alloy:v1.21.3` | `127.0.0.1:4317` (gRPC)، `4318` (HTTP)، `12345` (UI) | دریافت OTLP و توزیع به Loki/Tempo/Prometheus. |
| `tempo` | `grafana/tempo:2.7.1` | `127.0.0.1:3200` | Traceها. |
| `prometheus` | `prom/prometheus:v3.2.1` | `127.0.0.1:9090` | دریافت remote-write فعال؛ نگهداری ۱۵ روز. |
| `grafana` | `grafana/grafana:11.5.2` | `127.0.0.1:3000` | کاربر/رمز ادمین از `.env`؛ داشبوردها از `observability/grafana`. |

همه bindها روی `127.0.0.1` هستند؛ پیش‌فرض چیزی روی شبکه محلی باز نیست.

<a id="sec-5"></a>

### ۳.۲ تنظیمات کانتینر وب

```
ASPNETCORE_ENVIRONMENT=Development
ConnectionStrings__Postgres=Host=postgres;Port=5432;Database=whyland;...
Redis__ConnectionString=redis:6379,abortConnect=false
Payment__Provider=ZarinPal
ZarinPal__MerchantId=<از .env، پیش‌فرض GUID صفر>
ZarinPal__UseSandbox=true
Sms__Provider=WhylandSms
SmsProvider__BaseUrl=http://whylandsms:8080
SmsProvider__ApiKey=<کلید مشترک>
Auth__GoogleClientId / Auth__GoogleClientSecret   (اختیاری)
Observability__OtlpEndpoint=http://alloy:4317
Observability__EnablePrometheus=true
```

volume `uploads_data` روی `/app/wwwroot/uploads` مانت می‌شود. Dockerfile پوشه‌های image و media را پیش از mount می‌سازد تا healthcheck ذخیره‌سازی در اولین اجرا پوشه قابل نوشتن پیدا کند.

<a id="sec-6"></a>

### ۳.۳ compose دیباگ

`compose.debug.yaml` فقط `whylandweb` (build دیباگ) را روی `http://localhost:5182` اجرا می‌کند، با همان وابستگی‌های Postgres/Redis و volume دیباگر. سرویس SMS و استک مشاهده‌پذیری را **start نمی‌کند**؛ اپ به ارائه‌دهنده تنظیم‌شده برمی‌گردد و نبود collector صرفاً یعنی trace ارسال نمی‌شود.

```bash
docker compose -f compose.debug.yaml up --build
```

<a id="sec-7"></a>

## ۴. اجرای محلی با `dotnet run`

<a id="sec-8"></a>

### ۴.۱ فقط زیرساخت

```bash
docker compose up -d postgres redis whylandsms
```

پیش‌فرض‌های توسعه انتظار دارند:

- PostgreSQL روی `localhost:5432` (`appsettings.json`)، در حالی که compose پورت `5433` را باز می‌کند. یا Postgres محلی روی 5432 داشته باشید یا override کنید:
  ```bash
  export ConnectionStrings__Postgres="Host=localhost;Port=5433;Database=whyland;Username=postgres;Password=<password>"
  ```
- Redis روی `localhost:6380` (`appsettings.Development.json`) که با mapping compose می‌خواند.
- SMS روی `http://localhost:5090` با کلید `dev-only-sms-key` (در `launchSettings.json` پروژه SMS تنظیم شده است).

<a id="sec-9"></a>

### ۴.۲ اپ وب

```bash
dotnet run --project src/Whyland.Web
```

| پروفایل | آدرس |
|---|---|
| `http` | `http://localhost:5182` |
| `https` | `https://localhost:7010` و `http://localhost:5182` |

در استارتاپ، اپ:

1. مایگریشن‌های EF Core را اعمال می‌کند (`DatabaseInitializer`).
2. نقش‌ها، مجوزها، نقش-مجوزهای پایه، سوپرادمین از `Admin:*` و کاتالوگ پیش‌فرض `SiteSettings` را سید می‌کند.
3. اگر `DataSeeding:Enabled` روشن باشد (در `appsettings.json` روشن است) دیتاست JSON را سید می‌کند.
4. اگر کلید Google نباشد یک هشدار لاگ می‌کند و start می‌شود.

<a id="sec-10"></a>

### ۴.۳ سرویس SMS

```bash
dotnet run --project src/Whyland.Sms
# http://localhost:5090  — API در /api/v1/sms، پنل در /، OpenAPI در /openapi/v1.json
```

ورود پنل با `SmsService:PanelUsername` / `PanelPassword` است (`panel` / `dev-panel-password` در `appsettings.json`؛ در compose از `.env`).

<a id="sec-11"></a>

## ۵. پایگاه‌داده

<a id="sec-12"></a>

### ۵.۱ مایگریشن‌ها

یک مایگریشن وجود دارد: `20261201114825_Init` (schemaهای `identity`، `catalog`، `commerce`، `learning`، `blog`، `interactions`، `settings`، `content`).

مایگریشن‌ها هنگام استارت وب خودکار اعمال می‌شوند. برای کار دستی:

```bash
dotnet ef migrations add <Name> \
  --project src/Whyland.Infrastructure \
  --startup-project src/Whyland.Web

dotnet ef database update \
  --project src/Whyland.Infrastructure \
  --startup-project src/Whyland.Web
```

`DesignTimeDbContextFactory` connection string را از `WHYLAND_POSTGRES_CONNECTION_STRING`، سپس `src/Whyland.Web/appsettings.json` و بعد `appsettings.Development.json` می‌خواند.

<a id="sec-13"></a>

### ۵.۲ ریست

```bash
docker compose down -v          # دیتابیس، Redis، uploads و volumeهای تلمتری محلی را پاک می‌کند
docker compose up -d postgres redis
```

در استارت بعدی وب، schema و داده‌های seed از صفر ساخته می‌شوند.

<a id="sec-14"></a>

## ۶. اولین ورود

| حساب | اطلاعات ورود | منبع |
|---|---|---|
| سوپرادمین | موبایل `09120000000`، رمز `Whyland@1234` | `Admin:PhoneNumber` + پیش‌فرض `AdminAccountOptions.Password`؛ نام پیش‌فرض `Whyland Admin` |
| کاربران نمونه | موبایل‌های `seed-data.json`، رمز `Whyland@1234` | `DefaultPassword` در JSON |
| مشتری seed SQL (اختیاری) | موبایل `09121234567`، رمز `Test@12345` | `scripts/dev-seed.sql` |

سیدر **هرگز رمز موجود را بازنویسی نمی‌کند**؛ فقط هنگام ساخت حساب، رمز پیش‌فرض را هش می‌کند. بعد از اولین ورود از `/Password/Change` آن را عوض کنید.

ورود به پنل: `http://localhost:5000/Admin/Home/Index` (یا `/Admin`). پنل به `dashboard.view` نیاز دارد که نقش‌های SuperAdmin و Admin سیدشده دارند.

<a id="sec-15"></a>

### ۶.۱ سید SQL اختیاری

`scripts/dev-seed.sql` یک دیتاست جایگزین فقط-SQL است (۲ مدرس، ۱۶ دوره منتشرشده، ۳ سفارش، کد تخفیف، علاقه‌مندی و مدیای محافظت‌شده). idempotent است و به سیدر JSON وابسته نیست.

```bash
docker exec -i whyland-postgres-1 psql -U postgres -d whyland -v ON_ERROR_STOP=1 < scripts/dev-seed.sql
```

<a id="sec-16"></a>

## ۷. ورود با گوگل

گوگل اختیاری است. client id/secret را در `.env` یا configuration بگذارید؛ بدون آن‌ها دکمه رندر نمی‌شود و اپ یک هشدار استارتاپ می‌دهد. مراحل کامل، redirect URIها و رفتار callback در [Whyland-Auth-Setup-fa.md](Whyland-Auth-Setup-fa.md) آمده است.

<a id="sec-17"></a>

## ۸. دارایی‌های فرانت‌اند

پروژه وب از Tailwind CSS 4 استفاده می‌کند:

```bash
cd src/Whyland.Web
npm install
npm run build     # یا: npm run watch
```

پنل SMS build مستقل Tailwind (`src/Whyland.Sms/package.json`) و وابستگی کلاینت SignalR دارد. فقط هنگام تغییر استایل یا اسکریپت پنل دوباره build کنید.

<a id="sec-18"></a>

## ۹. مشاهده‌پذیری

| Endpoint | معنی |
|---|---|
| `GET /health` | همه بررسی‌های ثبت‌شده (Postgres، storage، Redis) به JSON. |
| `GET /health/live` | فقط زنده بودن پروسه؛ بدون وابستگی. |
| `GET /health/ready` | آمادگی: PostgreSQL + پوشه آپلود. Redis گزارش می‌شود اما الزامی نیست. |
| `GET /metrics` | خروجی Prometheus وقتی `Observability:EnablePrometheus` روشن است. |

با استک compose:

- Grafana `http://127.0.0.1:3000` — داشبوردهای آماده: overview، business، logs، traces.
- Alloy UI `http://127.0.0.1:12345` — سلامت پایپ‌لاین.
- Loki `:3100`، Tempo `:3200` و Prometheus `:9090` بک‌اندهای کوئری‌اند؛ اپ فقط `Observability:OtlpEndpoint` را می‌شناسد.

برای اپ محلی، `Observability__OtlpEndpoint` را روی `http://localhost:4317` بگذارید تا تلمتری به استک compose برسد.

<a id="sec-19"></a>

## ۱۰. build، فرمت و بررسی‌ها

```bash
dotnet build Whyland.slnx -c Debug
dotnet tool run csharpier check .

# اخطارهای مستندات XML در یک پاس:
dotnet build Whyland.slnx -c Debug -p:GenerateDocumentationFile=true --no-incremental
```

CSharpier فرمتر مخزن است. `dotnet build` آن را اجرا نمی‌کند؛ پیش از کامیت `dotnet tool run csharpier format .` را اجرا کنید.

<a id="sec-20"></a>

## ۱۱. عیب‌یابی

| نشانه | علت / راه‌حل |
|---|---|
| خطای استارت `Connection string 'Postgres' is not configured` | `ConnectionStrings:Postgres` تنظیم نشده؛ در configuration یا environment بگذارید. |
| اتصال Npgsql روی 5432 رد می‌شود | اجرای محلی در حالی که compose پورت **5433** را باز می‌کند؛ connection string را override کنید یا Postgres را روی 5432 اجرا کنید. |
| دکمه گوگل در صفحه ورود نیست | `Auth:GoogleClientId` / `Secret` خالی است؛ Auth Setup را ببینید. |
| کد پیامک نمی‌آید | `Sms:Provider` روی `WhylandSms` است اما `SmsProvider:BaseUrl` در دسترس نیست یا API key با `SmsService:ApiKey` نمی‌خواند. اگر نام provider چیز دیگری باشد، stub استفاده می‌شود. |
| صفحه پرداخت فقط «درگاه بانکی» دارد | `Payment:Provider` روی `Simulated` است (پیش‌فرض توسعه). برای هر سه روش `ZarinPal` بگذارید. |
| صفحات مدیریت به access denied می‌روند | حساب `dashboard.view` ندارد؛ با سوپرادمین سیدشده وارد شوید یا مجوز را به نقش بدهید. |
| `/uploads/media/...` مقدار 404 می‌دهد | عمدی است: مدیای محافظت‌شده فقط از `/media/episodes/{id}/video` و `/media/attachments/{id}` سرو می‌شود. |
| سفارش Pending می‌ماند و کد تخفیف رزرو شده | بازه worker انقضا/ساعت دیتابیس؛ `Payment:PendingOrderExpirationMinutes`، `ExpirationSweepIntervalSeconds` و لاگ‌ها را ببینید. |
| Redis در دسترس نیست | سایت همچنان مرور می‌شود؛ سبد و کش تا برگشتن Redis خطا می‌دهند (`abortConnect=false`). |
| کانتینر در اولین اجرا unhealthy است | دسترسی پوشه uploads و `WHYLAND_POSTGRES_PASSWORD` را بررسی کنید؛ `/health/ready` بررسی خطادار را برمی‌گرداند. |
| `dotnet ef` connection پیدا نمی‌کند | `WHYLAND_POSTGRES_CONNECTION_STRING` را ست کنید یا از appsettings پروژه وب استفاده کنید. |

<a id="sec-21"></a>

## ۱۲. ساختار مخزن

```
compose.yaml / compose.debug.yaml     استک محلی
observability/                        Loki، Tempo، Prometheus، Alloy و provisioning گریفانا
scripts/dev-seed.sql                  دیتاست SQL اختیاری
src/Whyland.Shared                   Result/Error، DTO، enum، ابزار متن
src/Whyland.Domain                   موجودیت‌ها، شناسه‌ها، خطاها، قرارداد ریپازیتوری
src/Whyland.Application              فیچرها، اعتبارسنج‌ها، پورت‌ها، گزینه‌ها
src/Whyland.Infrastructure           EF Core، Dapper، Redis، ذخیره‌سازی، پرداخت، سیدرها
src/Whyland.Web                      MVC عمومی + Razor Pages مدیریت
src/Whyland.Sms                      شبیه‌ساز SMS + پنل
src/Whyland.Sms.Provider             کلاینت HTTP پیامک
public-template/                      مرجع طراحی HTML استاتیک (سرو نمی‌شود)
Documentation/                        همین مجموعه مستندات
```

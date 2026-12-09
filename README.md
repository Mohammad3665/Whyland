# Whyland | وایلند

**A Persian-language online learning platform for courses, articles, and student learning.**  
**پلتفرم آموزش آنلاین فارسی‌زبان برای دوره‌ها، مقاله‌ها و یادگیری دانشجویان.**

Whyland is an ASP.NET Core application that brings together a public course catalogue, a blog, a student learning area, online payments, and a permission-based administration panel. Its services are orchestrated with Docker Compose and use PostgreSQL, Redis, and an observability stack.

وایلند یک اپلیکیشن مبتنی بر ASP.NET Core است که بخش‌های مختلف یک پلتفرم آموزشی را در کنار هم قرار می‌دهد؛ از جمله کاتالوگ عمومی دوره‌ها، وبلاگ، پنل یادگیری دانشجویان، پرداخت آنلاین و پنل مدیریت مبتنی بر نقش و مجوز. سرویس‌های پروژه با Docker Compose اجرا می‌شوند و از PostgreSQL، Redis و زیرساخت پایش و مشاهده‌پذیری استفاده می‌کنند.

---

## Contents | فهرست مطالب

- [Features | امکانات](#features--امکانات)
- [Technology Stack | فناوری‌های استفاده‌شده](#technology-stack--فناوریهای-استفادهشده)
- [Run with Docker | اجرا با داکر](#run-with-docker--اجرا-با-داکر)
- [Development Accounts | حساب‌های توسعه](#development-accounts--حسابهای-توسعه)
- [Configuration | پیکربندی](#configuration--پیکربندی)
- [Project Structure | ساختار پروژه](#project-structure--ساختار-پروژه)
- [Documentation | مستندات](#documentation--مستندات)
- [Local Development | اجرای محلی](#local-development--اجرای-محلی)
- [Project Pictures | تصاویر پروژه](#project-pictures--تصاویر-پروژه)

---

<a id="features--امکانات"></a>
## Features | امکانات

| Area | English | فارسی |
|---|---|---|
| Storefront | Configurable home page, course catalogue with filtering, sorting and pagination, course details, curriculum, Q&A, blog, FAQ, contact page and search suggestions. | صفحه اصلی قابل تنظیم، کاتالوگ دوره‌ها با فیلتر، مرتب‌سازی و صفحه‌بندی، جزئیات دوره، سرفصل‌ها، پرسش‌وپاسخ، وبلاگ، سوالات متداول، صفحه تماس و پیشنهادهای جست‌وجو. |
| Accounts | SMS one-time-password sign-in, password sign-in, registration, Google sign-in, password setup, change and recovery, and user profile. | ورود با رمز یک‌بارمصرف پیامکی یا گذرواژه، ثبت‌نام، ورود با گوگل، تنظیم و تغییر و بازیابی گذرواژه و پروفایل کاربری. |
| Commerce | Shopping cart, coupon validation, order creation, payment integration, payment callback verification, course enrolment and invoices. | سبد خرید، اعتبارسنجی کد تخفیف، ایجاد سفارش، اتصال به درگاه پرداخت، بررسی نتیجه پرداخت، ثبت‌نام در دوره و صدور فاکتور. |
| Learning | Protected course videos, free previews, downloadable attachments, playback resume and learning progress tracking. | پخش محافظت‌شده ویدئوهای دوره، پیش‌نمایش رایگان، فایل‌های ضمیمه قابل دریافت، ادامه پخش از محل قبلی و ثبت میزان پیشرفت یادگیری. |
| Engagement | Course and blog comments with replies, wishlist, sales metrics and platform statistics. | دیدگاه و پاسخ برای دوره‌ها و مطالب وبلاگ، فهرست علاقه‌مندی‌ها، شاخص‌های فروش و آمار پلتفرم. |
| Administration | Dashboard, sales reports, course and category management, lessons and attachments, users, instructors, roles, permissions, orders, payments, invoices, coupons, blog, FAQs, site settings, global search and recycle bin. | داشبورد و گزارش فروش، مدیریت دوره‌ها و دسته‌بندی‌ها، درس‌ها و فایل‌های ضمیمه، کاربران، مدرسان، نقش‌ها و مجوزها، سفارش‌ها، پرداخت‌ها، فاکتورها، کدهای تخفیف، وبلاگ، سوالات متداول، تنظیمات سایت، جست‌وجوی سراسری و زباله‌دان. |
| SMS | Dedicated SMS service with a versioned API, message templates, an authenticated management panel and live updates through SignalR. | سرویس مستقل پیامک با API نسخه‌بندی‌شده، قالب پیام، پنل مدیریت احراز هویت‌شده و به‌روزرسانی زنده از طریق SignalR. |
| Operations | Docker multi-stage builds, database migrations and seeding, health checks, metrics, traces, logs and Grafana dashboards. | ساخت چندمرحله‌ای Docker، مهاجرت و مقداردهی اولیه پایگاه داده، بررسی سلامت سرویس‌ها، متریک‌ها، ردگیری‌ها، لاگ‌ها و داشبوردهای Grafana. |

---

<a id="technology-stack--فناوری‌های-استفاده‌شده"></a>
## Technology Stack | فناوری‌های استفاده‌شده

| Layer | Technology |
|---|---|
| Runtime | .NET 10 (`net10.0`), ASP.NET Core MVC and Razor Pages |
| Database | PostgreSQL 18, Entity Framework Core 10 and Dapper |
| Cache and Cart | Redis 8 |
| Authentication | Cookie authentication, BCrypt, SMS OTP and Google OAuth 2.0 |
| Payments | ZarinPal REST v4 and payment simulator for development |
| UI | Razor, Bootstrap-based RTL theme and vanilla JavaScript |
| Observability | OpenTelemetry, Grafana Alloy, Loki, Tempo, Prometheus and Grafana |
| SMS | Standalone ASP.NET Core service and Refit typed HTTP client (`Whyland.Sms.Provider`) |

The solution contains seven projects with dependencies directed toward the core layers: `Web → Infrastructure → Application → Domain → Shared`, alongside the standalone `Sms` host and the `Sms.Provider` client library.

این راهکار شامل هفت پروژه است. وابستگی لایه‌ها به سمت هسته برنامه هدایت می‌شود: `Web → Infrastructure → Application → Domain → Shared`. دو پروژه مستقل `Sms` و کتابخانه کلاینت `Sms.Provider` نیز در کنار آن قرار دارند.

---

<a id="run-with-docker--اجرا-با-داکر"></a>
## Run with Docker | اجرا با داکر

### Prerequisites | پیش‌نیازها

- Docker Engine and Docker Compose v2
- The following ports should be available: `5000`, `5090`, `5433`, `6380`, `3000`, `3100`, `3200`, and `9090`.

- نصب Docker Engine و Docker Compose نسخه ۲
- پورت‌های `5000`، `5090`، `5433`، `6380`، `3000`، `3100`، `3200` و `9090` باید آزاد باشند.

### Start the application | اجرای برنامه

```bash
# 1. Create the environment file
cp .env.example .env

# 2. Set the required secrets in .env
#    WHYLAND_POSTGRES_PASSWORD
#    WHYLAND_SMS_API_KEY
#    WHYLAND_SMS_PANEL_PASSWORD
#    WHYLAND_GRAFANA_PASSWORD

# 3. Build and start the services
 docker compose up --build
```

فایل `.env.example` را به `.env` کپی کنید، مقادیر محرمانه موردنیاز را تنظیم کنید و سپس سرویس‌ها را با دستور زیر بسازید و اجرا کنید:

```bash
docker compose up --build
```

### Service URLs | نشانی سرویس‌ها

| Service | URL |
|---|---|
| Web application | http://localhost:5000 |
| SMS management panel | http://localhost:5090 |
| Grafana | http://localhost:3000 |
| PostgreSQL | `127.0.0.1:5433` |
| Redis | `127.0.0.1:6380` |

در اولین اجرا، برنامه مهاجرت‌های EF Core را اعمال می‌کند و داده‌های اولیه شامل نقش‌ها، مجوزها، تنظیمات و حساب مدیر اصلی را ایجاد می‌کند. در صورت فعال بودن `DataSeeding:Enabled`، داده‌های نمونه نیز درج می‌شوند. پس از بالا آمدن سرویس‌ها، وضعیت سلامت برنامه را از نشانی زیر بررسی کنید:

`http://localhost:5000/health/ready`

### Google Sign-In | ورود با گوگل

Google sign-in is optional. Add the OAuth client ID and client secret to `.env`, then register `http://localhost:5000/signin-google` as an authorized redirect URI in Google Cloud.

ورود با گوگل اختیاری است. شناسه و کلید محرمانه OAuth را در فایل `.env` قرار دهید و نشانی `http://localhost:5000/signin-google` را به‌عنوان آدرس مجاز بازگشت (Redirect URI) در Google Cloud ثبت کنید.

---

<a id="development-accounts--حسابهای-توسعه"></a>
## Development Accounts | حساب‌های توسعه

The following credentials are intended for local development environments. Change default passwords before using the application in any shared or deployed environment.

اطلاعات ورود زیر مخصوص محیط توسعه محلی است. پیش از استفاده از برنامه در محیط مشترک یا عملیاتی، گذرواژه‌های پیش‌فرض را تغییر دهید.

| Purpose | Credentials |
|---|---|
| Super admin | Phone: `09120000000` · Password: `Whyland@1234` · Email: `admin@whyland.local` |
| Sample users | 25 sample accounts · Password: `Whyland@1234` |
| Optional SQL dataset | Phone: `09121234567` · Password: `Test@12345` |
| SMS panel | Username: `WHYLAND_SMS_PANEL_USERNAME` (default: `panel`) · Password: set in `.env` |
| Grafana | Username and password: `WHYLAND_GRAFANA_USER` / `WHYLAND_GRAFANA_PASSWORD` |

The super-admin password is applied when the account is first created. You can change it from `/Password/Change`.

گذرواژه مدیر اصلی هنگام ایجاد اولیه حساب تنظیم می‌شود. برای تغییر آن پس از ورود، از مسیر `/Password/Change` استفاده کنید.

---

<a id="configuration--پیکربندی"></a>
## Configuration | پیکربندی

The application uses standard ASP.NET Core configuration sources: `appsettings*.json`, environment variables and user secrets. Docker Compose maps `.env` values to the environment variables consumed by the application.

برنامه از روش‌های استاندارد پیکربندی ASP.NET Core استفاده می‌کند: فایل‌های `appsettings*.json`، متغیرهای محیطی و User Secrets. در Docker Compose مقادیر فایل `.env` به متغیرهای محیطی موردنیاز برنامه نگاشت می‌شوند.

### Main settings | تنظیمات اصلی

| Key | Default | Description |
|---|---|---|
| `ConnectionStrings:Postgres` | `localhost:5432` | PostgreSQL connection |
| `Redis:ConnectionString` | `localhost:6379` | Redis connection for cart and cache (`6380` in Compose) |
| `Admin:PhoneNumber` / `Admin:Password` | `09120000000` / `Whyland@1234` | Initial super-admin account |
| `DataSeeding:Enabled` | `true` | Enables sample data seeding |
| `Auth:OtpExpiryMinutes` / `OtpMaxAttempts` / `OtpResendCooldownSeconds` | `2` / `5` / `60` | OTP settings |
| `Auth:PasswordMaxFailedAttempts` / `PasswordLockoutMinutes` | `5` / `15` | Password lockout settings |
| `Auth:GoogleClientId` / `GoogleClientSecret` | Empty | Google sign-in credentials |
| `Payment:Provider` | `Simulated` (development) / `ZarinPal` (Compose) | Payment provider selection |
| `Payment:PendingOrderExpirationMinutes` | `30` | Pending order expiration |
| `Sms:Provider` / `SmsProvider:BaseUrl` / `ApiKey` | `WhylandSms` / `localhost:5090` | SMS provider configuration |
| `FileStorage:MaxFileSizeBytes` | `10 MB` | Maximum upload size |
| `Learning:EpisodeCompletionThreshold` | `0.9` | Episode completion threshold |
| `Observability:OtlpEndpoint` | Empty | OpenTelemetry export endpoint |

For the complete configuration reference, see the [Development Guide](Documentation/Whyland-Development-Guide.md).

برای مشاهده فهرست کامل تنظیمات، مقادیر پیش‌فرض و توضیحات هر گزینه، به [راهنمای توسعه](Documentation/Whyland-Development-Guide-fa.md) مراجعه کنید.

---

<a id="project-structure--ساختار-پروژه"></a>
## Project Structure | ساختار پروژه

```text
Whyland.slnx                  Solution file
compose.yaml                  Main Docker Compose stack
compose.debug.yaml            Debug Docker Compose configuration
.env.example                  Environment variable template
src/
  Whyland.Shared/             Shared results, errors, DTOs, filters and constants
  Whyland.Domain/              Domain entities, typed IDs, rules and repository contracts
  Whyland.Application/         CQRS, MediatR, validators, ports, options and services
  Whyland.Infrastructure/      EF Core, Dapper, Redis, storage, payments, SMS and seeding
  Whyland.Web/                 MVC controllers, Razor Pages, views and JavaScript
  Whyland.Sms/                 Standalone SMS service, management panel and API
  Whyland.Sms.Provider/        Typed HTTP client for the SMS API
scripts/dev-seed.sql            Optional SQL development dataset
observability/                 Alloy, Loki, Tempo, Prometheus and Grafana configuration
Documentation/                 English and Persian project documentation
public-template/               Static HTML design reference
metronic_html_v8.3.3_demo1/     Vendor theme design reference
```

- **Whyland.Shared:** انواع نتیجه و خطا، DTOها، فیلترها و ثابت‌های مشترک
- **Whyland.Domain:** موجودیت‌های دامنه، شناسه‌های نوع‌دار، قواعد دامنه و قرارداد مخازن داده
- **Whyland.Application:** الگوی CQRS، ابزار MediatR، اعتبارسنج‌ها، درگاه‌ها، تنظیمات و سرویس‌ها
- **Whyland.Infrastructure:** ارتباط با پایگاه داده، Redis، ذخیره‌سازی فایل، پرداخت، پیامک و داده‌های اولیه
- **Whyland.Web:** کنترلرهای MVC، صفحات Razor، Viewها و کدهای JavaScript
- **Whyland.Sms:** سرویس مستقل پیامک، پنل مدیریت و API
- **Whyland.Sms.Provider:** کلاینت HTTP نوع‌دار برای API پیامک

---

<a id="documentation--مستندات"></a>
## Documentation | مستندات

Project documentation is provided in English and Persian. Persian documents use the `-fa` suffix.

مستندات پروژه به دو زبان انگلیسی و فارسی ارائه شده‌اند. نام فایل‌های فارسی با پسوند `-fa` مشخص می‌شود.

| Topic | English | فارسی |
|---|---|---|
| Architecture, layers and design patterns | [Architecture](Documentation/Whyland-Architecture.md) | [معماری](Documentation/Whyland-Architecture-fa.md) |
| Setup, Docker and configuration | [Development Guide](Documentation/Whyland-Development-Guide.md) | [راهنمای توسعه](Documentation/Whyland-Development-Guide-fa.md) |
| Google sign-in, OTP, passwords and permissions | [Auth Setup](Documentation/Whyland-Auth-Setup.md) | [تنظیمات احراز هویت](Documentation/Whyland-Auth-Setup-fa.md) |
| Application workflows | [Flows](Documentation/Whyland-Flows.md) | [جریان‌های برنامه](Documentation/Whyland-Flows-fa.md) |
| Database initialization and seeding | [Data Seeding](Documentation/Whyland-Data-Seeding.md) | [مقداردهی اولیه داده‌ها](Documentation/Whyland-Data-Seeding-fa.md) |
| Software requirements | [SRS](Documentation/Whyland-SRS.md) | [نیازمندی‌های نرم‌افزار](Documentation/Whyland-SRS-fa.md) |
| Entities and database model | [Entities](Documentation/Whyland-Entities.md) | [موجودیت‌ها](Documentation/Whyland-Entities-fa.md) |
| SMS service API and panel | [SMS API](Documentation/Whyland-Sms-Api.md) | [API پیامک](Documentation/Whyland-Sms-Api-fa.md) |

**Suggested reading order:** Architecture → Development Guide → Auth Setup → Flows → Data Seeding → SRS → Entities → SMS API.

**ترتیب پیشنهادی مطالعه:** معماری ← راهنمای توسعه ← تنظیمات احراز هویت ← جریان‌های برنامه ← مقداردهی اولیه داده‌ها ← نیازمندی‌های نرم‌افزار ← موجودیت‌ها ← API پیامک.

---

<a id="local-development--اجرای-محلی"></a>
## Local Development | اجرای محلی

### Prerequisites | پیش‌نیازها

- .NET 10 SDK
- PostgreSQL
- Redis

- نصب .NET 10 SDK
- نصب و راه‌اندازی PostgreSQL
- نصب و راه‌اندازی Redis

### Commands | دستورات

```bash
# Restore local .NET tools
 dotnet tool restore

# Build the solution
 dotnet build Whyland.slnx -c Debug

# Run the web application
 dotnet run --project src/Whyland.Web
```

Run the SMS service separately when needed:

```bash
dotnet run --project src/Whyland.Sms
```

برنامه وب را می‌توان پس از آماده‌سازی پایگاه داده و Redis با دستورات بالا اجرا کرد. برای اجرای سرویس پیامک نیز از دستور جداگانه استفاده کنید.

EF Core commands use the infrastructure project and the web project as the startup project:

```bash
dotnet ef <command> --project src/Whyland.Infrastructure --startup-project src/Whyland.Web
```

---


---

<a id="project-pictures--تصاویر-پروژه"></a>
## Screenshots | تصاویر پروژه

### Public Website | وب‌سایت عمومی

| Homepage | Courses |
|---|---|
| ![Homepage](screenshots/public/homepage.png) | ![Courses](screenshots/public/courses.png) |

| Course Details | User Profile |
|---|---|
| ![Course Details](screenshots/public/course.png) | ![Profile](screenshots/public/profile.png) |

### Support Tickets | تیکت‌های پشتیبانی

![Support Ticket](screenshots/public/profile-tickets.png)

---

### Admin Panel | پنل مدیریت

| Admin Dashboard | Course Management |
|---|---|
| ![Admin Dashboard](screenshots/admin/admin.png) | ![Admin Courses](screenshots/admin/admin-courses.png) |

| User Management | Orders Management |
|---|---|
| ![Admin Users](screenshots/admin/admin-users.png) | ![Admin Orders](screenshots/admin/admin-orders.png) |

| Payments Management | Sales Report |
|---|---|
| ![Admin Payments](screenshots/admin/admin-payments.png) | ![Sales Report](screenshots/admin/admin-sales-report.png) |

| Support Tickets | Ticket Details |
|---|---|
| ![Admin Tickets](screenshots/admin/admin-profile-tickets.png) | ![Ticket Details](screenshots/admin/admin-profile-ticket-details.png) |

---

### SMS Management Panel | پنل مدیریت پیامک

| SMS Dashboard | Messages |
|---|---|
| ![SMS Dashboard](screenshots/sms-panel/sms-panel.png) | ![Messages](screenshots/sms-panel/messages.png) |

### Message Templates | قالب‌های پیام

![SMS Templates](screenshots/sms-panel/templates.png)

---
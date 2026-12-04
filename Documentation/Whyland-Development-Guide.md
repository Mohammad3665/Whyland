# Whyland — Development and Operations Guide

> Everything a new developer or operator needs to run this repository: prerequisites, configuration, Docker topology, migrations, seeding, admin access, observability, checks and common failures.

<!-- toc:start -->
## Contents

- [1. Prerequisites](#sec-1)
- [2. Configuration files](#sec-2)
  - [2.1 Configuration reference](#config-ref)
- [3. Run the whole stack with Docker](#sec-3)
  - [3.1 Services, ports and health](#sec-4)
  - [3.2 What the web container is given](#sec-5)
  - [3.3 Debug compose](#sec-6)
- [4. Run locally with `dotnet run`](#sec-7)
  - [4.1 Infrastructure only](#sec-8)
  - [4.2 The web app](#sec-9)
  - [4.3 The SMS service](#sec-10)
- [5. Database](#sec-11)
  - [5.1 Migrations](#sec-12)
  - [5.2 Reset](#sec-13)
- [6. First sign-in](#sec-14)
  - [6.1 Optional SQL development seed](#sec-15)
- [7. Google sign-in](#sec-16)
- [8. Front-end assets](#sec-17)
- [9. Observability](#sec-18)
- [10. Build, format and checks](#sec-19)
- [11. Troubleshooting](#sec-20)
- [12. Repository layout](#sec-21)

---

<!-- toc:end -->

<a id="sec-1"></a>

## 1. Prerequisites

| Tool | Version / note |
|---|---|
| .NET SDK | **10.0** (`net10.0`); the Docker images use `mcr.microsoft.com/dotnet/sdk:10.0` and `aspnet:10.0` |
| Docker Desktop / Engine | With Compose v2 (for PostgreSQL, Redis, SMS, observability) |
| Node.js + npm | Only needed when changing Tailwind styles (optional; compiled CSS is committed) |
| Git Bash | The project is developed on Windows; commands below use POSIX syntax |

Local tools are pinned in `dotnet-tools.json`:

```bash
dotnet tool restore        # installs csharpier 1.3.0 and dotnet-ef 10.0.13
```

<a id="sec-2"></a>

## 2. Configuration files

| File | Purpose |
|---|---|
| `.env.example` | Template for `.env`; documents every secret the compose stack interpolates. |
| `.env` | **Not committed.** Real local values (`WHYLAND_POSTGRES_PASSWORD`, SMS keys, Grafana password, optional Google keys). |
| `src/Whyland.Web/appsettings.json` | Production-shaped defaults: connection string, auth/OTP limits, admin account, seeding, storage, payments, Redis, rate limits, Serilog. |
| `src/Whyland.Web/appsettings.Development.json` | Development overrides: Redis `localhost:6380`, payment provider `Simulated`, Prometheus metrics on, console + rolling file logs. |
| `src/Whyland.Sms/appsettings.json` | SMS simulator: API key (empty by default), panel credentials, retention limits. |

Secrets belong in `.env`, user-secrets (`UserSecretsId` is set for both web projects) or environment variables — never in committed JSON.

<a id="config-ref"></a>

### 2.1 Configuration reference

Every section the app reads, with the shipped default (`appsettings.json`, Development overrides in brackets).

| Section:Key | Default | Purpose |
|---|---|---|
| `ConnectionStrings:Postgres` | `Host=localhost;Port=5432;Database=whyland;Username=postgres;Password=postgres` | Npgsql connection string |
| `Sms:Provider` | `WhylandSms` | `WhylandSms` uses the HTTP provider; any other value uses the logging stub |
| `Auth:OtpCodeLength` | `6` | OTP digit count |
| `Auth:OtpExpiryMinutes` | `2` | OTP lifetime |
| `Auth:OtpMaxAttempts` | `5` | Wrong-code attempts before the code is burned |
| `Auth:OtpResendCooldownSeconds` | `60` | Minimum gap between sends |
| `Auth:OtpSmsTemplateCode` | `SMS-OTP-001` | Template used for the code |
| `Auth:PasswordMinLength` | `8` | Password policy |
| `Auth:PasswordMaxFailedAttempts` | `5` | Failures before lockout |
| `Auth:PasswordLockoutMinutes` | `15` | Lockout duration |
| `Auth:GoogleClientId` / `GoogleClientSecret` | empty | Google is enabled only when both are set |
| `Auth:GoogleReadPersonalDetails` | `false` | Requests birthday/gender scopes and fills blank profile fields |
| `Admin:PhoneNumber` | `09120000000` | Super admin sign-in number |
| `Admin:Email` | `admin@whyland.local` | Contact e-mail only |
| `Admin:FirstName` / `LastName` | `Whyland` / `Admin` | Display name |
| `Admin:Password` | `Whyland@1234` | Used only when the account is created |
| `DataSeeding:Enabled` | `true` | Runs the JSON sample seeder |
| `DataSeeding:JsonFilePath` | `Persistence/Seeders/Data/seed-data.json` | Dataset location (content root, then base directory) |
| `FileStorage:RootPath` | `wwwroot/uploads/images` | Public image root |
| `FileStorage:Areas` | `courses`, `instructors`, `blogs`, `profiles`, `content`, `settings` | Sub-folder per image purpose |
| `FileStorage:MaxFileSizeBytes` | `10485760` (10 MB) | Image upload ceiling |
| `EpisodeVideo:RootPath` / `VideoDirectory` | `wwwroot/uploads/media` / `videos` | Protected video storage |
| `EpisodeVideo:MaxFileSizeBytes` | `524288000` (500 MB) | Video ceiling |
| `EpisodeVideo:MaxDurationSeconds` | `86400` | 24-hour duration ceiling |
| `EpisodeAttachment:RootPath` / `AttachmentDirectory` | `wwwroot/uploads/media` / `files` | Protected attachment storage |
| `EpisodeAttachment:MaxAttachmentSizeBytes` | `104857600` (100 MB) | Per-file ceiling |
| `EpisodeAttachment:MaxAttachmentsPerEpisode` | `10` | Attachments per episode |
| `EpisodeAttachment:AllowedExtensions` | pdf, zip, rar, 7z, office, txt, mp3 | Extension allowlist |
| `Learning:EpisodeCompletionThreshold` | `0.9` | Share of duration counted as watched |
| `SmsProvider:BaseUrl` | `http://localhost:5090` | SMS service address |
| `SmsProvider:ApiKey` | `dev-only-sms-key` | Sent as `X-Sms-Api-Key` |
| `SmsProvider:TimeoutSeconds` | `15` | HTTP timeout |
| `Redis:ConnectionString` | `localhost:6379` (`6380` in Development) | Cart + cache |
| `Redis:InstanceName` | `whyland:` | Cache key prefix |
| `Redis:DefaultExpirationMinutes` | `1440` | Default cache lifetime |
| `RateLimiting:Auth` | `20 / 60 s` | Sign-in and password endpoints |
| `RateLimiting:Media` | `120 / 60 s` | Protected streaming/downloads |
| `RateLimiting:Coupon` | `20 / 60 s` | Coupon attempts |
| `Payment:Provider` | `ZarinPal` (`Simulated` in Development) | Available checkout methods |
| `Payment:PendingOrderExpirationMinutes` | `30` | Pending order window |
| `Payment:ExpirationSweepIntervalSeconds` | `60` | Expiry worker interval |
| `Payment:ExpirationBatchSize` | `100` | Max orders per sweep batch |
| `Payment:SimulatorUrl` | `/Checkout/Simulate` | Local gateway page |
| `Payment:Description` | `خرید دوره در وایلند` | Gateway description |
| `ZarinPal:MerchantId` | all-zero GUID | Provider merchant id (sandbox placeholder) |
| `ZarinPal:UseSandbox` | `true` | Sandbox vs production endpoints |
| `Observability:ServiceName` | `Whyland.Web` | Resource service name |
| `Observability:OtlpEndpoint` | empty | OTLP gRPC target; empty disables export |
| `Observability:EnablePrometheus` | `false` (`true` in Development) | Exposes `/metrics` |
| `Observability:SlowRequestThresholdMs` | `1000` | Slow request warning |
| `Observability:SlowHandlerThresholdMs` | `500` | Slow handler warning |
| `Observability:SlowDbQueryThresholdMs` | `250` | Slow SQL warning |
| `Observability:SlowExternalCallThresholdMs` | `1000` | Slow outbound HTTP warning |
| `Serilog:MinimumLevel` / `WriteTo` | Information; Console (`+ File` in Development) | Structured logging sinks |
| `Logging:LogLevel` | Default Information, ASP.NET Warning | Framework log levels |

<a id="sec-3"></a>

## 3. Run the whole stack with Docker

```bash
cp .env.example .env
# edit .env: compose refuses to start until WHYLAND_POSTGRES_PASSWORD,
# WHYLAND_SMS_API_KEY, WHYLAND_SMS_PANEL_PASSWORD and WHYLAND_GRAFANA_PASSWORD are set
docker compose up --build
```

<a id="sec-4"></a>

### 3.1 Services, ports and health

| Service | Image | Host address | Notes |
|---|---|---|---|
| `postgres` | `postgres:18-alpine` | `127.0.0.1:5433` → 5432 | DB `whyland`, user `postgres`; named volume `whyland-postgres-data`; `pg_isready` healthcheck. |
| `redis` | `redis:8-alpine` | `127.0.0.1:6380` → 6379 | AOF on; `redis-cli ping` healthcheck. |
| `whylandsms` | built from `src/Whyland.Sms/Dockerfile` | `127.0.0.1:5090` → 8080 | `ASPNETCORE_ENVIRONMENT=Development`; API/panel credentials from `.env`. |
| `whylandweb` | built from `src/Whyland.Web/Dockerfile` | `127.0.0.1:5000` → 8080 | Waits for healthy Postgres/Redis and a started SMS/Alloy; healthcheck calls `/health/ready`. |
| `loki` | `grafana/loki:3.4.2` | `127.0.0.1:3100` | Log storage. |
| `alloy` | `grafana/alloy:v1.21.3` | `127.0.0.1:4317` (gRPC), `4318` (HTTP), `12345` (UI) | Receives OTLP, fans out to Loki/Tempo/Prometheus. |
| `tempo` | `grafana/tempo:2.7.1` | `127.0.0.1:3200` | Traces. |
| `prometheus` | `prom/prometheus:v3.2.1` | `127.0.0.1:9090` | Remote-write receiver enabled; 15-day retention. |
| `grafana` | `grafana/grafana:11.5.2` | `127.0.0.1:3000` | Admin user/password from `.env`; dashboards provisioned from `observability/grafana`. |

All host bindings are `127.0.0.1`, so nothing is exposed on the LAN by default.

<a id="sec-5"></a>

### 3.2 What the web container is given

```
ASPNETCORE_ENVIRONMENT=Development
ConnectionStrings__Postgres=Host=postgres;Port=5432;Database=whyland;...
Redis__ConnectionString=redis:6379,abortConnect=false
Payment__Provider=ZarinPal
ZarinPal__MerchantId=<from .env, default all-zero GUID>
ZarinPal__UseSandbox=true
Sms__Provider=WhylandSms
SmsProvider__BaseUrl=http://whylandsms:8080
SmsProvider__ApiKey=<shared key>
Auth__GoogleClientId / Auth__GoogleClientSecret   (optional)
Observability__OtlpEndpoint=http://alloy:4317
Observability__EnablePrometheus=true
```

The uploads volume `uploads_data` is mounted at `/app/wwwroot/uploads`. The Dockerfile creates the image/media directories before the volume mount so the storage health check finds a writable path on first run.

<a id="sec-6"></a>

### 3.3 Debug compose

`compose.debug.yaml` runs only `whylandweb` (Debug build) on `http://localhost:5182`, with the same Postgres/Redis dependencies and the debugger volume. It does **not** start the SMS service or observability stack; the app falls back to the configured provider and an unreachable collector is simply absent.

```bash
docker compose -f compose.debug.yaml up --build
```

<a id="sec-7"></a>

## 4. Run locally with `dotnet run`

<a id="sec-8"></a>

### 4.1 Infrastructure only

```bash
docker compose up -d postgres redis whylandsms
```

The development defaults expect:

- PostgreSQL on `localhost:5432` (`appsettings.json`), while the compose file publishes `5433`. Either run a local PostgreSQL on 5432 or override:
  ```bash
  export ConnectionStrings__Postgres="Host=localhost;Port=5433;Database=whyland;Username=postgres;Password=<password>"
  ```
- Redis on `localhost:6380` (`appsettings.Development.json`), matching the compose mapping.
- SMS at `http://localhost:5090` with key `dev-only-sms-key` (`launchSettings.json` of the SMS project sets that key).

<a id="sec-9"></a>

### 4.2 The web app

```bash
dotnet run --project src/Whyland.Web
```

| Profile | URL |
|---|---|
| `http` | `http://localhost:5182` |
| `https` | `https://localhost:7010` and `http://localhost:5182` |

On startup the app:

1. Applies EF Core migrations (`DatabaseInitializer`).
2. Seeds system roles, permissions, role-permission baselines, the super admin from `Admin:*`, and the default `SiteSettings` catalog.
3. Seeds the JSON sample dataset when `DataSeeding:Enabled` is true (it is true in `appsettings.json`).
4. Logs one warning when Google credentials are absent, then starts.

<a id="sec-10"></a>

### 4.3 The SMS service

```bash
dotnet run --project src/Whyland.Sms
# http://localhost:5090  — API at /api/v1/sms, panel at /, OpenAPI at /openapi/v1.json
```

The panel sign-in uses `SmsService:PanelUsername` / `PanelPassword` (`panel` / `dev-panel-password` in `appsettings.json`; the compose deployment uses `.env`).

<a id="sec-11"></a>

## 5. Database

<a id="sec-12"></a>

### 5.1 Migrations

There is one migration: `20261201114825_Init` (schemas `identity`, `catalog`, `commerce`, `learning`, `blog`, `interactions`, `settings`, `content`).

Migrations are applied automatically on web startup. For manual work:

```bash
dotnet ef migrations add <Name> \
  --project src/Whyland.Infrastructure \
  --startup-project src/Whyland.Web

dotnet ef database update \
  --project src/Whyland.Infrastructure \
  --startup-project src/Whyland.Web
```

`DesignTimeDbContextFactory` resolves the connection string from `WHYLAND_POSTGRES_CONNECTION_STRING`, then from `src/Whyland.Web/appsettings.json`, then `appsettings.Development.json`.

<a id="sec-13"></a>

### 5.2 Reset

```bash
docker compose down -v          # DESTROYS the local database, Redis, uploads and telemetry volumes
docker compose up -d postgres redis
```

On the next web start the schema and seed data are rebuilt from scratch.

<a id="sec-14"></a>

## 6. First sign-in

| Account | Credentials | Source |
|---|---|---|
| Super admin | phone `09120000000`, password `Whyland@1234` | `Admin:PhoneNumber` + `AdminAccountOptions.Password` default; name defaults to `Whyland Admin` |
| Sample users | `seed-data.json` phones, password `Whyland@1234` | `DefaultPassword` in the JSON |
| SQL dev seed customer (optional) | phone `09121234567`, password `Test@12345` | `scripts/dev-seed.sql` |

The seeder **never overwrites an existing password**; it only hashes the default while creating the account. Change it from `/Password/Change` after the first sign-in.

Admin panel entry point: `http://localhost:5000/Admin/Home/Index` (or `/Admin`). The panel requires `dashboard.view`, which the seeded SuperAdmin and Admin roles hold.

<a id="sec-15"></a>

### 6.1 Optional SQL development seed

`scripts/dev-seed.sql` is an alternative, SQL-only dataset (2 instructors, 16 published courses, 3 orders, coupons, favorites, protected media). It is idempotent and independent of the JSON seeder.

```bash
docker exec -i whyland-postgres-1 psql -U postgres -d whyland -v ON_ERROR_STOP=1 < scripts/dev-seed.sql
```

<a id="sec-16"></a>

## 7. Google sign-in

Google is optional. Set the client id/secret in `.env` or configuration; without them the button is not rendered and the app logs a single startup warning. Full steps, redirect URIs and the callback behaviour are in [Whyland-Auth-Setup.md](Whyland-Auth-Setup.md).

<a id="sec-17"></a>

## 8. Front-end assets

The web project uses Tailwind CSS 4:

```bash
cd src/Whyland.Web
npm install
npm run build     # or: npm run watch
```

The SMS panel has its own Tailwind build (`src/Whyland.Sms/package.json`) and SignalR client dependency. Rebuild only when changing styles or panel scripts.

<a id="sec-18"></a>

## 9. Observability

| Endpoint | Meaning |
|---|---|
| `GET /health` | All registered checks (Postgres, storage, Redis) as JSON. |
| `GET /health/live` | Process liveness only; no dependency checks. |
| `GET /health/ready` | Readiness: PostgreSQL + upload directory. Redis is reported but not required. |
| `GET /metrics` | Prometheus exposition when `Observability:EnablePrometheus` is true. |

With the compose stack:

- Grafana `http://127.0.0.1:3000` — provisioned dashboards: overview, business, logs, traces.
- Alloy UI `http://127.0.0.1:12345` — pipeline health.
- Loki `:3100`, Tempo `:3200`, Prometheus `:9090` are query backends; the app only ever knows `Observability:OtlpEndpoint`.

For a locally run app, point `Observability__OtlpEndpoint` at `http://localhost:4317` to ship telemetry into the compose stack.

<a id="sec-19"></a>

## 10. Build, format and checks

```bash
dotnet build Whyland.slnx -c Debug
dotnet tool run csharpier check .

# documentation warnings (XML comments) in one pass:
dotnet build Whyland.slnx -c Debug -p:GenerateDocumentationFile=true --no-incremental
```

CSharpier is the repository's formatter. `dotnet build` does not run it automatically; use `dotnet tool run csharpier format .` before committing.

<a id="sec-20"></a>

## 11. Troubleshooting

| Symptom | Cause / fix |
|---|---|
| Startup throws `Connection string 'Postgres' is not configured` | `ConnectionStrings:Postgres` missing; set it in configuration or environment. |
| `Npgsql` connection refused on port 5432 | Local run while compose publishes **5433**; override the connection string or run Postgres on 5432. |
| Login page has no Google button | `Auth:GoogleClientId` / `Secret` empty; see Auth Setup. |
| SMS codes never arrive | `Sms:Provider` is `WhylandSms` but `SmsProvider:BaseUrl` is unreachable, or the API key mismatches `SmsService:ApiKey`. The stub provider is used when the provider name is anything else. |
| Payment page only offers “bank gateway” | `Payment:Provider` is `Simulated` (development default). Set `ZarinPal` to offer all three methods. |
| Admin pages redirect to access denied | The account lacks `dashboard.view`; use the seeded super admin or grant the permission to its role. |
| `/uploads/media/...` returns 404 | Intentional: protected media is served only through `/media/episodes/{id}/video` and `/media/attachments/{id}`. |
| Orders stay pending and coupon stays reserved | Expiration worker interval/DB clock; inspect `Payment:PendingOrderExpirationMinutes`, `ExpirationSweepIntervalSeconds` and the logs. |
| Redis unavailable | The site still browses; cart and cache calls fail until Redis returns (`abortConnect=false`). |
| Container unhealthy on first run | Check the uploads volume permissions and `WHYLAND_POSTGRES_PASSWORD`; `/health/ready` returns the failing check. |
| `dotnet ef` cannot find a connection | Set `WHYLAND_POSTGRES_CONNECTION_STRING` or use the web project's appsettings. |

<a id="sec-21"></a>

## 12. Repository layout

```
compose.yaml / compose.debug.yaml     local stack
observability/                        Loki, Tempo, Prometheus, Alloy, Grafana provisioning
scripts/dev-seed.sql                  optional SQL dataset
src/Whyland.Shared                   Result/Error, DTOs, enums, text helpers
src/Whyland.Domain                   entities, identifiers, errors, repository contracts
src/Whyland.Application              features, validators, ports, options
src/Whyland.Infrastructure           EF Core, Dapper, Redis, storage, payments, seeders
src/Whyland.Web                      public MVC + admin Razor Pages
src/Whyland.Sms                      SMS simulator + panel
src/Whyland.Sms.Provider             SMS HTTP client
public-template/                      static HTML design reference (not served)
Documentation/                        this documentation set
```

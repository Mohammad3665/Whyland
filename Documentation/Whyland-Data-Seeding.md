# Whyland — Database Initialization and Data Seeding

> What runs on startup, in which order, what is inserted, how repeat runs behave, and how to use the optional SQL dataset.

<!-- toc:start -->
## Contents

- [1. Startup sequence](#sec-1)
- [2. Configuration](#sec-2)
- [3. Infrastructure seeding](#sec-3)
  - [3.1 Roles](#sec-4)
  - [3.2 Permissions](#sec-5)
  - [3.3 Role-permission baseline](#sec-6)
  - [3.4 Super admin](#sec-7)
  - [3.5 Default role backfill](#sec-8)
  - [3.6 Site settings](#sec-9)
- [4. JSON sample data](#sec-10)
  - [4.1 Dataset](#sec-11)
  - [4.2 Order of insertion](#sec-12)
  - [4.3 Idempotency keys](#sec-13)
  - [4.4 Failure behaviour](#sec-14)
- [5. Optional SQL dataset](#sec-15)
- [6. Resetting and controlling seeding](#sec-16)
- [7. Practical notes](#sec-17)

---

<!-- toc:end -->

<a id="sec-1"></a>

## 1. Startup sequence

`Program` calls `app.Services.InitializeDatabaseAsync()` after middleware setup. `DatabaseInitializer` opens one scope and runs:

```
ApplyMigrations()                 → EF Core migrations (single migration: 20261201114825_Init)
SeedDatabaseAsync(admin, logger)  → roles, permissions, role-permission baseline, super admin, default role backfill, site settings
SeedSampleDataAsync(...)          → JSON sample dataset, only when DataSeeding:Enabled is true
```

The app then starts. A failure in any step aborts startup; there is no “continue with an empty database” mode.

<a id="sec-2"></a>

## 2. Configuration

```json
"Admin": {
  "PhoneNumber": "09120000000",
  "Email": "admin@whyland.local",
  "FirstName": "Whyland",
  "LastName": "Admin",
  "Password": "Whyland@1234"
},
"DataSeeding": {
  "Enabled": true,
  "JsonFilePath": "Persistence/Seeders/Data/seed-data.json"
}
```

`Admin:*` binds to `AdminAccountOptions`. `Password`, `FirstName` and `LastName` have the defaults shown even when absent from JSON. `DataSeeding:JsonFilePath` is resolved relative to the content root, then the application base directory; an absolute path also works.

**The admin password is applied only while the account is created.** An existing super admin keeps its password across restarts.

<a id="sec-3"></a>

## 3. Infrastructure seeding

<a id="sec-4"></a>

### 3.1 Roles

If the `Roles` table is completely empty, four system roles are inserted:

| Name | Title | System |
|---|---|---|
| `SuperAdmin` | مدیر ارشد | yes |
| `Admin` | مدیر | yes |
| `Instructor` | مدرس | yes |
| `User` | کاربر عادی | yes |

System roles are protected from rename/delete by the domain.

<a id="sec-5"></a>

### 3.2 Permissions

The full key list from `Permissions` is inserted by key. Existing keys are left untouched, and keys added to the code later are inserted on the next startup. Human-readable Persian names are stored with each row.

<a id="sec-6"></a>

### 3.3 Role-permission baseline

- `SuperAdmin` receives **every** permission, including ones added later.
- `Admin` receives dashboard, course/category CRUD, user CRUD, orders/payments/invoices view, coupon CRUD, blog/blog-category CRUD, site FAQ CRUD, comments view/delete and settings view/edit. It deliberately does **not** receive role/permission management.
- `Instructor` receives dashboard, courses view/create/edit and categories view.
- `User` receives none.

Only missing pairs are inserted, so a permission removed by an operator is re-granted by the baseline on the next start (the baseline is declarative). A baseline key that the permission list does not define throws and stops startup, by design.

<a id="sec-7"></a>

### 3.4 Super admin

The seeder looks for the account already holding `SuperAdmin`:

1. If none exists: normalize `Admin:PhoneNumber`; refuse and warn when it is blank, already used, or the names violate `User` rules; otherwise create the account with the configured names/e-mail, hash `Admin:Password`, assign `SuperAdmin`.
2. If one exists: ensure the role assignment exists and, when `Admin:PhoneNumber` differs and is free, rebind the number. The password is never changed.
3. Audit columns are stamped by the interceptor; the seeder does not write them.

<a id="sec-8"></a>

### 3.5 Default role backfill

Every live account without the `User` role receives it. This repairs accounts created before the role existed or imported outside the normal flows.

<a id="sec-9"></a>

### 3.6 Site settings

38 default `SiteSetting` rows are inserted if their key is missing (existing values are never overwritten):

| Group | Keys |
|---|---|
| General (6) | site title, description, copyright, dark logo, light logo, favicon |
| SEO (4) | meta title, meta description, meta keywords, OG image |
| Contact (11) | intro, phone, support hours, e-mail, e-mail response time, address, map embed, Telegram, Instagram, LinkedIn, YouTube |
| Home (17) | hero eyebrow/title/subtitle/CTA, featured-courses title/subtitle, LMS title/description/3 features/CTA, academy title/2 CTAs, blog title/subtitle |

Each row stores group, data type (`String`) and a Persian description used by the admin page.

<a id="sec-10"></a>

## 4. JSON sample data

<a id="sec-11"></a>

### 4.1 Dataset

`src/Whyland.Infrastructure/Persistence/Seeders/Data/seed-data.json` (copied to output) contains **25 records in each of 18 collections**:

| Collection | Purpose |
|---|---|
| `Users` | 25 accounts with profile fields, optional avatar under `/seeding/users/` |
| `InstructorProfiles` | 25 teaching profiles linked to users |
| `Categories` | 25 catalog categories (hierarchical via `ParentKey`) |
| `Courses` | 25 courses with price, discount, display status, flags, image `/seeding/courses/...`, category/instructor keys |
| `CourseSections` | 25 sections under courses |
| `Episodes` | 25 episodes with Aparat URLs and durations |
| `EpisodeAttachments` | 25 attachment metadata rows (`files/<32-hex>.<ext>`) |
| `CourseFaqs` | 25 course questions |
| `BlogCategories` | 25 blog categories |
| `BlogPosts` | 25 articles with author/category keys |
| `Faqs` | 25 site FAQs |
| `Coupons` | 25 coupons (percentage/fixed), validity as day offsets from seeding time |
| `Orders` | 25 orders with line items, status and relative creation date |
| `Payments` | 25 payment attempts linked to orders |
| `Invoices` | 25 invoices with frozen customer/money snapshots |
| `UserCourses` | 25 enrollments |
| `UserEpisodeProgresses` | 25 progress rows |
| `FavoriteCourses` | 25 wishlist links |
| `Comments` | 25 course/blog comments and replies |

`DefaultPassword` is `Whyland@1234`; every seeded account is hashed with it.

Seed images are expected under `src/Whyland.Web/wwwroot/seeding/{users,instructors,courses,blogs}`. The JSON references relative paths; the seeder stores the path and does not copy files.

<a id="sec-12"></a>

### 4.2 Order of insertion

Users → profiles/roles → instructor profiles (+ Instructor role) → categories → courses (+ relations) → sections → episodes (+ video URL) → attachments → course FAQs → blog categories → posts → site FAQs → coupons → orders (+ items) → payments → invoices → enrollments → progress → favorites → comments.

<a id="sec-13"></a>

### 4.3 Idempotency keys

| Entity | Matched on |
|---|---|
| User | phone **or** e-mail |
| UserProfile / UserRole / ExternalLogin | user id / (user, role) |
| InstructorProfile | user id |
| Category | name + parent + Latin name |
| Course | slug |
| CourseSection | course + title |
| Episode | section + title |
| EpisodeAttachment | episode + file name |
| CourseFaq | course + title |
| BlogCategory / BlogPost | slug |
| Faq | title |
| Coupon | normalized code |
| Order | user + creation date/time + status |
| Payment | authority |
| Invoice | invoice number |
| UserCourse / UserEpisodeProgress / FavoriteCourse | (user, course) / (user, episode) |
| Comment | target + author + body |

A second startup therefore inserts nothing; edited rows are not reset.

<a id="sec-14"></a>

### 4.4 Failure behaviour

- Missing file: warning, seeding skipped (`DataSeeding:Enabled` stays true).
- Unreadable/null JSON: warning, skipped.
- A JSON entity refused by its own invariants: `InvalidOperationException` stops startup, naming the entity and JSON key. This is intentional: a bad dataset must not silently half-seed.

<a id="sec-15"></a>

## 5. Optional SQL dataset

`scripts/dev-seed.sql` is independent of the JSON seeder and useful when you want a small, fixed commerce dataset without the 25×18 sample.

It provides:

- 2 instructors and 1 test customer (`09121234567` / `Test@12345`, bcrypt via `pgcrypto`);
- 6 categories and 16 published courses with sections, episodes, descriptions and course FAQs;
- 9 favorites (more than one page at 6 per page);
- 3 orders: 2 paid (7 owned courses) and 1 pending;
- payments and invoices for the paid orders;
- enrollments and a little progress;
- protected media rows for a free preview and a locked episode per course (files already present under the protected media root);
- 2 coupons.

Every insert is guarded by a natural key, so it is safe to re-run:

```bash
docker exec -i whyland-postgres-1 psql -U postgres -d whyland -v ON_ERROR_STOP=1 < scripts/dev-seed.sql
```

The script assumes the schema and seeded roles already exist (start the web app once first).

<a id="sec-16"></a>

## 6. Resetting and controlling seeding

| Goal | Action |
|---|---|
| Disable JSON sample data | `DataSeeding:Enabled=false` (or `DataSeeding__Enabled=false`) |
| Use another dataset | Point `DataSeeding:JsonFilePath` at another file with the same shape |
| Re-seed from scratch | `docker compose down -v`, start Postgres, start the web app |
| Keep data, rerun seeds | Just restart; all seeders are idempotent |
| Change the admin number | Edit `Admin:PhoneNumber` and restart; the seeder rebinds it if the new number is free |
| Change the admin password | Sign in and use `/Password/Change`; editing the setting has no effect on an existing account |

<a id="sec-17"></a>

## 7. Practical notes

- The JSON file is `Content` with `CopyToOutputDirectory=PreserveNewest`, so a published build carries it unless the configuration path is changed.
- Sample users receive the `User` role; instructor profiles additionally receive `Instructor`.
- Seeded orders/payments/invoices exercise the admin commerce screens; they do not grant real access beyond the `UserCourses` rows the dataset declares.
- The seeder never clears or truncates anything.

# Whyland — Entities and Database Model

> The persistence model as mapped by `WhylandDbContext` and the `Persistence/Configurations` classes. PostgreSQL; migration `20261201114825_Init` creates every table below.

<!-- toc:start -->
## Contents

- [1. Conventions used in the tables](#sec-1)
- [2. Schema map](#sec-2)
- [3. Identity](#sec-3)
  - [3.1 User — `identity.Users`](#sec-4)
  - [3.2 UserProfile — `identity.UserProfiles`](#sec-5)
  - [3.3 InstructorProfile — `identity.InstructorProfiles`](#sec-6)
  - [3.4 ExternalLogin — `identity.ExternalLogins`](#sec-7)
  - [3.5 OtpRequest — `identity.OtpRequests`](#sec-8)
  - [3.6 Role — `identity.Roles`](#sec-9)
  - [3.7 Permission — `identity.Permissions`](#sec-10)
  - [3.8 UserRole — `identity.UserRoles`](#sec-11)
  - [3.9 RolePermission — `identity.RolePermissions`](#sec-12)
- [4. Catalog](#sec-13)
  - [4.1 Category — `catalog.Categories`](#sec-14)
  - [4.2 Course — `catalog.Courses`](#sec-15)
  - [4.3 CourseCategory — `catalog.CourseCategories`](#sec-16)
  - [4.4 CourseInstructor — `catalog.CourseInstructors`](#sec-17)
  - [4.5 CourseSection — `catalog.CourseSections`](#sec-18)
  - [4.6 Episode — `catalog.Episodes`](#sec-19)
  - [4.7 EpisodeAttachment — `catalog.EpisodeAttachments`](#sec-20)
  - [4.8 CourseFaq — `catalog.CourseFaqs`](#sec-21)
- [5. Commerce](#sec-22)
  - [5.1 Coupon — `commerce.Coupons`](#sec-23)
  - [5.2 Order — `commerce.Orders`](#sec-24)
  - [5.3 OrderItem — `commerce.OrderItems`](#sec-25)
  - [5.4 Payment — `commerce.Payments`](#sec-26)
  - [5.5 Invoice — `commerce.Invoices`](#sec-27)
  - [5.6 InvoiceItem — `commerce.InvoiceItems`](#sec-28)
- [6. Learning](#sec-29)
  - [6.1 UserCourse — `learning.UserCourses`](#sec-30)
  - [6.2 UserEpisodeProgress — `learning.UserEpisodeProgresses`](#sec-31)
- [7. Blog](#sec-32)
  - [7.1 BlogCategory — `blog.BlogCategories`](#sec-33)
  - [7.2 BlogPost — `blog.BlogPosts`](#sec-34)
- [8. Interactions](#sec-35)
  - [8.1 Comment — `interactions.Comments`](#sec-36)
  - [8.2 FavoriteCourse — `interactions.FavoriteCourses`](#sec-37)
- [9. Settings](#sec-38)
  - [9.1 SiteSetting — `settings.SiteSettings`](#sec-39)
- [10. Content](#sec-40)
  - [10.1 Faq — `content.Faqs`](#sec-41)
- [11. Support](#sec-45)
  - [11.1 TicketDepartment — `support.TicketDepartments`](#sec-46)
  - [11.2 TicketTopic — `support.TicketTopics`](#sec-47)
  - [11.3 Ticket — `support.Tickets`](#sec-48)
  - [11.4 TicketMessage — `support.TicketMessages`](#sec-49)
  - [11.5 TicketAttachment — `support.TicketAttachments`](#sec-50)
- [12. Enumerations](#sec-42)
- [13. Relationship summary](#sec-43)
- [14. Mapping and query notes](#sec-44)

---

<!-- toc:end -->

<a id="sec-1"></a>

## 1. Conventions used in the tables

| Convention | Meaning |
|---|---|
| `Field` | Public property name on the domain entity. |
| `Type` | CLR/domain type. Identifiers are strongly typed wrappers (`UserId`, `CourseId`, …) over `Guid` or `long`. |
| `Constraints` | Length, required/optional, uniqueness, foreign key and key rules enforced by the domain or the EF mapping. |
| `Notes` | Behaviour, defaults and how the field is used. |

Additional rules that apply to every table:

1. **Audit fields** — every entity deriving from `BaseEntity<TId>` (28 of the 36 entities) carries `CreatedAt DateTime`, `CreatedBy UserId?`, `UpdatedAt DateTime?` and `UpdatedBy UserId?`. `AuditableEntityInterceptor` writes them just before save, and each table lists all four as separate rows. Database types: `timestamp with time zone` (required for `CreatedAt`, nullable for `UpdatedAt`) and nullable `uuid` for the two user references.
2. **Soft-delete fields** — `IsDeleted bool`, `DeletedAt DateTime?` and `DeletedBy UserId?` exist only on `ISoftDeletable` types (19 entities: Role, Permission, Category, Course, CourseSection, Episode, EpisodeAttachment, CourseFaq, Coupon, Order, Invoice, BlogCategory, BlogPost, Comment, SiteSetting, Faq, TicketDepartment, TicketTopic, Ticket). `OnModelCreating` attaches the global `IsDeleted = false` filter, and each of those tables lists the three rows.
3. **Rows without the full audit set** — `ExternalLogin`, `UserRole`, `RolePermission`, `UserCourse` and `FavoriteCourse` own only `CreatedAt`; `UserEpisodeProgress` keeps its own `CreatedAt`/`UpdatedAt`; `CourseCategory` and `CourseInstructor` carry only the two key columns. None of these is auditable or soft-deletable.
4. Timestamps are UTC. Money is `decimal` in Toman. Nullable foreign keys mean "optional relation".

<a id="sec-2"></a>

## 2. Schema map

| Schema | Tables |
|---|---|
| `identity` | Users, UserProfiles, InstructorProfiles, ExternalLogins, OtpRequests, Roles, Permissions, UserRoles, RolePermissions |
| `catalog` | Categories, Courses, CourseCategories, CourseInstructors, CourseSections, Episodes, EpisodeAttachments, CourseFaqs |
| `commerce` | Orders, OrderItems, Payments, Invoices, InvoiceItems, Coupons |
| `learning` | UserCourses, UserEpisodeProgresses |
| `blog` | BlogCategories, BlogPosts |
| `interactions` | Comments, FavoriteCourses |
| `settings` | SiteSettings |
| `content` | Faqs |
| `support` | TicketDepartments, TicketTopics, Tickets, TicketMessages, TicketAttachments |

<a id="sec-3"></a>

## 3. Identity

<a id="sec-4"></a>

### 3.1 User — `identity.Users`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `UserId` (Guid) | PK; generated on create | Single scalar id on the wire |
| `FirstName` | `string` | required, ≤100 | Display name, used by admin filters and invoices |
| `LastName` | `string` | ≤100, may be empty | Provider may release no family name |
| `PhoneNumber` | `string?` | ≤20; unique when present; normalized before save | Password sign-in identifier; OTP bind target |
| `Email` | `string?` | ≤256; unique when present; case-insensitive | Google linking key when verified |
| `PasswordHash` | `string?` | ≤512; BCrypt | Null for OTP/Google-only accounts |
| `IsActive` | `bool` | default true | Inactive accounts cannot sign in |
| `LastLoginAt` | `DateTime?` | UTC | Set by `RecordSuccessfulLogin` |
| `FailedLoginAttempts` | `int` | ≥0 | Incremented per wrong password |
| `LockoutUntilUtc` | `DateTime?` | UTC | Set after `Auth:PasswordMaxFailedAttempts` (5) for `PasswordLockoutMinutes` (15) |
| `Profile` | `UserProfile?` | 1:1 | Optional profile row |
| `InstructorProfile` | `InstructorProfile?` | 1:1 | Present only for instructors |
| `UserRoles` | `ICollection<UserRole>` | 1:n | Role assignments |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-5"></a>

### 3.2 UserProfile — `identity.UserProfiles`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `UserId` | `UserId` (Guid) | PK + FK → Users; one row per user | Shared primary key |
| `User` | `User` | required nav | — |
| `BirthDate` | `DateOnly?` | not in the future | Entered and shown as Jalali |
| `Gender` | `Gender?` | `Male`/`Female` | Optional |
| `Avatar` | `string?` | ≤256; relative path | Served from the image storage root |
| `AvatarIsUserChoice` | `bool` | default false | True once the owner uploads or removes an avatar; blocks provider overwrite |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. No soft delete |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-6"></a>

### 3.3 InstructorProfile — `identity.InstructorProfiles`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `UserId` | `UserId` (Guid) | PK + FK → Users, unique | One profile per instructor |
| `User` | `User` | required nav | — |
| `ProfileImage` | `string?` | ≤256 | Relative image path |
| `Bio` | `string?` | ≤1000 | Short card text |
| `Biography` | `string?` | ≤4000 | Long page text |
| `Specialization` | `string?` | ≤200 | Free text |
| `Website` | `string?` | ≤256 | Free text link |
| `LinkedIn` | `string?` | ≤256 | Free text link |
| `Instagram` | `string?` | ≤256 | Free text link |
| `ShebaNumber` | `string?` | ≤26; 24 digits, no `IR` prefix | Profile-only; no payout process |
| `BankAccountNumber` | `string?` | ≤26; 6–20 digits | Profile-only |
| `CourseInstructors` | `ICollection<CourseInstructor>` | 1:n | Taught courses |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. No soft delete |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-7"></a>

### 3.4 ExternalLogin — `identity.ExternalLogins`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `ExternalLoginId` (Guid) | PK | — |
| `UserId` | `UserId` (Guid) | FK → Users, required | A user may have several providers |
| `Provider` | `string` | required, ≤100, unique with `ProviderKey` | e.g. `Google` |
| `ProviderKey` | `string` | required, ≤256, unique with `Provider` | Provider subject |
| `CreatedAt` | `DateTime` | UTC | Only timestamp; not a `BaseEntity` |
| `User` | `User` | required nav | — |

<a id="sec-8"></a>

### 3.5 OtpRequest — `identity.OtpRequests`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `OtpRequestId` (Guid) | PK | — |
| `PhoneNumber` | `string` | required, ≤20, normalized | Target number |
| `CodeHash` | `string` | required, ≤256 | Hash only; plaintext never persisted |
| `AttemptCount` | `int` | ≥0 | Grows on each wrong code |
| `MaxAttempts` | `int` | >0 | Copied from `Auth:OtpMaxAttempts` (5) at issue time |
| `ExpiresAt` | `DateTime` | UTC, required | `Auth:OtpExpiryMinutes` (2) after issue |
| `IsUsed` | `bool` | default false | Single use |
| `Purpose` | `OtpPurpose` | `Login`, `PasswordReset`, `PhoneBinding` | A code only works for its purpose |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. No soft delete |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-9"></a>

### 3.6 Role — `identity.Roles`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `RoleId` (long) | PK, identity | — |
| `Name` | `string` | required, ≤100, unique | Machine name (`SuperAdmin`, `Admin`, `Instructor`, `User`) |
| `Title` | `string` | required, ≤100 | Persian display title |
| `IsSystem` | `bool` | default false | System roles cannot be renamed or deleted |
| `UserRoles` | `ICollection<UserRole>` | 1:n | Assignments |
| `RolePermissions` | `ICollection<RolePermission>` | 1:n | Grants |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. `MarkDeleted` / `Restore` |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-10"></a>

### 3.7 Permission — `identity.Permissions`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `PermissionId` (long) | PK, identity | — |
| `Name` | `string` | required, ≤100 | Persian label |
| `Key` | `string` | required, ≤100, unique | Stable key checked by every policy, e.g. `course.edit` |
| `IsSystem` | `bool` | default false | System permissions are seeded, not created in the panel |
| `RolePermissions` | `ICollection<RolePermission>` | 1:n | Grants |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. Hidden from normal queries |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-11"></a>

### 3.8 UserRole — `identity.UserRoles`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `UserId` | `UserId` | PK part, FK → Users | Composite key with `RoleId` |
| `RoleId` | `RoleId` | PK part, FK → Roles | Duplicate assignment impossible |
| `CreatedAt` | `DateTime` | UTC | Set on insert |
| `User` / `Role` | nav | required | — |

<a id="sec-12"></a>

### 3.9 RolePermission — `identity.RolePermissions`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `RoleId` | `RoleId` | PK part, FK → Roles | Composite key with `PermissionId` |
| `PermissionId` | `PermissionId` | PK part, FK → Permissions | — |
| `CreatedAt` | `DateTime` | UTC | Set on insert |
| `Role` / `Permission` | nav | required | — |

<a id="sec-13"></a>

## 4. Catalog

<a id="sec-14"></a>

### 4.1 Category — `catalog.Categories`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `CategoryId` (long) | PK, identity | — |
| `Name` | `string` | required, ≤200 | Persian name |
| `LatinName` | `string` | required, ≤200 | Used by filters/URLs |
| `DisplayOrder` | `int` | ≥0 | Ordering inside the parent |
| `ParentId` | `CategoryId?` | FK → Categories; null = root | Tree depth ≤3, ≤3 children per parent |
| `IsActive` | `bool` | default true | Inactive branches disappear from public filters |
| `Parent` / `Children` | nav | self relation | — |
| `CourseCategories` | `ICollection<CourseCategory>` | 1:n | Courses in this category |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. `MarkDeleted` / `Restore` |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-15"></a>

### 4.2 Course — `catalog.Courses`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `CourseId` (long) | PK, identity | Used in cart, orders, media routes |
| `Name` | `string` | required, ≤200 | — |
| `LatinName` | `string` | required, ≤200 | — |
| `ShortDescription` | `string` | required, ≤500 | Card/list text |
| `Description` | `string?` | HTML; sanitized on write | Course page body |
| `Slug` | `string` | required, ≤300, unique; `[a-z0-9]+(-[a-z0-9]+)*` | Public URL key |
| `MainImage` | `string?` | ≤512 | Relative path under the image root |
| `Price` | `decimal?` | null = free; paid must be > 0 | Toman |
| `DiscountType` | `DiscountType` | `None`, `Percentage`, `FixedAmount` | — |
| `DiscountValue` | `decimal?` | percentage 0–100; fixed ≤ price; required when discount active | — |
| `IsSaleActive` | `bool` | default true | Purchase switch, independent of price |
| `DisplayStatus` | `DisplayStatus` | `Draft`, `Published`, `Hidden` | Only `Published` is public |
| `IsFeatured` | `bool` | — | Home page “featured” block |
| `IsAmazing` | `bool` | — | Home page “amazing” block |
| `CourseCategories` / `CourseInstructors` | collections | replace-all semantics | `ReplaceCategories` / `ReplaceInstructors` |
| `Sections` / `CourseFaqs` | collections | 1:n | Curriculum and Q&A |
| Derived | `IsFree`, `IsPaid`, `GetEffectivePrice()` | computed | Never stored |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-16"></a>

### 4.3 CourseCategory — `catalog.CourseCategories`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `CourseId` | `CourseId` | PK part, FK → Courses | Composite key |
| `CategoryId` | `CategoryId` | PK part, FK → Categories | Pair is unique |
| `Course` / `Category` | nav | required | — |

<a id="sec-17"></a>

### 4.4 CourseInstructor — `catalog.CourseInstructors`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `CourseId` | `CourseId` | PK part, FK → Courses | Composite key |
| `InstructorProfileId` | `InstructorProfileId` | PK part, FK → InstructorProfiles | Pair is unique |
| `Course` / `InstructorProfile` | nav | required | — |

<a id="sec-18"></a>

### 4.5 CourseSection — `catalog.CourseSections`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `CourseSectionId` (long) | PK, identity | — |
| `CourseId` | `CourseId` | FK → Courses, required | — |
| `Course` | `Course` | required nav | — |
| `Title` | `string` | required, ≤200 | — |
| `DisplayOrder` | `int` | ≥0 | Reorder handler rewrites it |
| `Episodes` | `ICollection<Episode>` | 1:n | — |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-19"></a>

### 4.6 Episode — `catalog.Episodes`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `EpisodeId` (long) | PK, identity | Used by media/progress routes |
| `SectionId` | `CourseSectionId` | FK → CourseSections, required | — |
| `Section` | `CourseSection` | required nav | — |
| `Title` | `string` | required, ≤200 | — |
| `Description` | `string?` | ≤2000 | Optional lesson text |
| `Video` | `string?` | ≤1024 total; storage key ≤512 or absolute http(s) URL | External URLs redirect; stored files stream |
| `Duration` | `TimeSpan?` | > 0 and ≤24 h when a video exists | Also read from uploaded MP4 metadata |
| `IsFree` | `bool` | default false | Free preview without enrollment |
| `DisplayOrder` | `int` | ≥0 | Ordering inside the section |
| `Attachments` | `ICollection<EpisodeAttachment>` | 1:n | Protected files |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-20"></a>

### 4.7 EpisodeAttachment — `catalog.EpisodeAttachments`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `EpisodeAttachmentId` (long) | PK, identity | — |
| `EpisodeId` | `EpisodeId` | FK → Episodes, required | Max 10 attachments per episode (upload policy) |
| `Episode` | `Episode` | required nav | — |
| `FileName` | `string` | required, ≤256 | Original display name |
| `StoragePath` | `string` | required, ≤512 | Protected storage key, never a public URL |
| `ContentType` | `string` | required, ≤128 | From the allowlist check |
| `Size` | `long` | > 0 | Bytes; 100 MB per-file ceiling |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. Purge removes the stored file |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-21"></a>

### 4.8 CourseFaq — `catalog.CourseFaqs`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `CourseFaqId` (long) | PK, identity | — |
| `CourseId` | `CourseId` | FK → Courses, required | — |
| `Course` | `Course` | required nav | — |
| `Title` | `string` | required, ≤200 | Question |
| `Description` | `string` | required, ≤2000 | Answer |
| `DisplayOrder` | `int` | ≥0 | — |
| `IsActive` | `bool` | default true | Hidden when false |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-22"></a>

## 5. Commerce

<a id="sec-23"></a>

### 5.1 Coupon — `commerce.Coupons`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `CouponId` (Guid) | PK | — |
| `Code` | `string` | required, ≤50, unique, normalized uppercase | Customer-entered key |
| `Type` | `CouponType` | `Percentage`, `FixedAmount` | — |
| `Value` | `decimal` | > 0; percentage ≤100 | — |
| `MinOrderAmount` | `decimal?` | ≥0 | Subtotal gate |
| `UsageLimit` | `int?` | > 0 when set | Total redemptions |
| `UsedCount` | `int` | ≥0, ≤ `UsageLimit` | Reserved atomically by conditional SQL update |
| `StartDate` / `EndDate` | `DateTime` | UTC; start < end | Applicability window |
| `IsActive` | `bool` | default true | Manual switch |
| `Orders` | `ICollection<Order>` | 1:n | Orders that used it |
| Derivation | `CalculateDiscount`, `HasUsageLeft`, `IsApplicableAt` | computed | — |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-24"></a>

### 5.2 Order — `commerce.Orders`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `OrderId` (Guid) | PK | Appears in result/callback URLs |
| `UserId` | `UserId` | FK → Users, required | Owner |
| `TotalAmount` | `decimal` | ≥0 | Frozen payable amount |
| `Status` | `OrderStatus` | `Pending`, `Paid`, `Cancelled`, `Failed` | Transitions are atomic in the repository |
| `PaidAt` | `DateTime?` | UTC | Set by `MarkPaid` |
| `ExpiresAt` | `DateTime?` | UTC | `Payment:PendingOrderExpirationMinutes` (30) after creation |
| `CouponId` | `CouponId?` | FK → Coupons | Null without a coupon |
| `CouponDiscountAmount` | `decimal` | ≥0 | Frozen discount value |
| `User` / `Coupon` | nav | required/optional | — |
| `OrderItems` / `Payments` | collections | 1:n | Lines and attempts |
| Behaviour | `IsPayable(now)`, `IsExpired(now)`, `CancelIfExpired`, `MarkPaid`, `MarkFailed`, `Cancel` | — | Only `Pending` orders change state |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. Admin list hides deleted rows |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-25"></a>

### 5.3 OrderItem — `commerce.OrderItems`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `OrderItemId` (long) | PK, identity | — |
| `OrderId` | `OrderId` | FK → Orders, required | — |
| `CourseId` | `CourseId` | FK → Courses, required | — |
| `Quantity` | `int` | ≥1; always 1 for a course | Cart enforces one seat per course |
| `UnitPrice` | `decimal` | ≥0 | Effective price frozen at checkout |
| `TotalPrice` | `decimal` | ≥0 | `UnitPrice × Quantity` |
| `Order` / `Course` | nav | required | — |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-26"></a>

### 5.4 Payment — `commerce.Payments`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `PaymentId` (Guid) | PK | — |
| `OrderId` | `OrderId` | FK → Orders, required | — |
| `PaymentMethod` | `PaymentMethod` | `BankGateway`, `ZarinPal`, `SnappPay` | Chosen method is final; callback must match a gateway for it |
| `Amount` | `decimal` | ≥0 | Copy of the order amount |
| `Status` | `PaymentStatus` | `Pending`, `Successful`, `Failed`, `Cancelled` | — |
| `Authority` | `string?` | ≤100; unique index when present | Provider handle; simulator uses `SIM…` |
| `TrackingNumber` | `string?` | ≤100; unique index when present | Provider reference on success |
| `PaidAt` | `DateTime?` | UTC | Set by `MarkSuccessful` |
| `Order` | `Order` | required nav | — |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. No soft delete |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-27"></a>

### 5.5 Invoice — `commerce.Invoices`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `InvoiceId` (Guid) | PK | Profile PDF/detail route id |
| `InvoiceNumber` | `string` | required, ≤50, unique | `WL-yyyyMMdd-<12 hex>` |
| `InvoiceDate` | `DateTime` | UTC | Issue time |
| `OrderId` | `OrderId` | FK → Orders, indexed | Application logic issues one invoice per order; no DB unique constraint |
| `PaymentId` | `PaymentId` | FK → Payments | Settling payment |
| `UserId` | `UserId` | FK → Users | Owner; checked on every read |
| `CustomerName` | `string` | required, ≤200 | Snapshot |
| `CustomerPhone` | `string` | required, ≤20 | Snapshot |
| `CustomerEmail` | `string` | required, ≤256 | Snapshot |
| `Subtotal` / `Discount` | `decimal` | ≥0 | Snapshots |
| `CouponCode` | `string?` | ≤50 | Snapshot of the code used |
| `CouponDiscount` | `decimal` | ≥0 | Snapshot |
| `Tax` | `decimal` | currently always 0 | Snapshot |
| `FinalAmount` | `decimal` | ≥0 | Snapshot |
| `PaymentStatus` | `PaymentStatus` | — | Snapshot of the payment status at issue |
| `Items` | owned `InvoiceLine` collection | 1:n | Materialized to InvoiceItems |
| `Order` / `User` | nav | required | — |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. Admin hides deleted rows |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-28"></a>

### 5.6 InvoiceItem — `commerce.InvoiceItems`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `InvoiceItemId` (Guid) | PK | — |
| `InvoiceId` | `InvoiceId` | FK → Invoices, required | — |
| `CourseId` | `CourseId` | FK → Courses | No navigation; snapshot only |
| `ProductName` | `string` | required, ≤200 | Course name at issue time |
| `Quantity` | `int` | ≥1 | — |
| `UnitPrice` / `Discount` / `TotalPrice` | `decimal` | ≥0 | Frozen values |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-29"></a>

## 6. Learning

<a id="sec-30"></a>

### 6.1 UserCourse — `learning.UserCourses`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `UserId` | `UserId` | PK part, FK → Users | Composite key with `CourseId` |
| `CourseId` | `CourseId` | PK part, FK → Courses | Unique enrollment pair |
| `OrderId` | `OrderId` | FK → Orders, required | Order that granted access |
| `PurchasedAt` | `DateTime` | UTC | Grant time |
| `User` / `Course` / `Order` | nav | required | — |

<a id="sec-31"></a>

### 6.2 UserEpisodeProgress — `learning.UserEpisodeProgresses`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `UserId` | `UserId` | PK part, FK → Users | Composite key with `EpisodeId` |
| `EpisodeId` | `EpisodeId` | PK part, FK → Episodes | — |
| `Status` | `EpisodeWatchStatus` | `NotWatched`, `InProgress`, `Watched`, `Locked` | `Locked` modelled but not enforced by a gating rule |
| `LastWatchedPosition` | `TimeSpan?` | 0…24 h (player clamps to 86400 s) | Resume point |
| `FirstWatchedAt` | `DateTime?` | UTC | First recorded playback |
| `CompletedAt` | `DateTime?` | UTC | Set by `Complete` |
| `LastWatchedAt` | `DateTime?` | UTC | Updated by `Touch` |
| `CreatedAt` / `UpdatedAt` | `DateTime` / `DateTime?` | UTC | Own timestamps, not the full audit set |
| `User` / `Episode` | nav | required | — |

<a id="sec-32"></a>

## 7. Blog

<a id="sec-33"></a>

### 7.1 BlogCategory — `blog.BlogCategories`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `BlogCategoryId` (long) | PK, identity | — |
| `Name` | `string` | required, ≤200 | — |
| `LatinName` | `string` | required, ≤200 | — |
| `Slug` | `string` | required, ≤300, unique | Public filter key |
| `DisplayOrder` | `int` | ≥0 | — |
| `ParentId` | `BlogCategoryId?` | FK → self; null = root | Tree like catalog categories |
| `IsActive` | `bool` | default true | — |
| `Parent` / `Children` / `BlogPosts` | nav | — | — |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-34"></a>

### 7.2 BlogPost — `blog.BlogPosts`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `BlogPostId` (long) | PK, identity | Comment target |
| `Title` | `string` | required, ≤200 | — |
| `ShortDescription` | `string` | required, ≤500 | List/card text |
| `Content` | `string` | required HTML; sanitized on write | Article body |
| `AuthorId` | `UserId` | FK → Users, required | — |
| `CategoryId` | `BlogCategoryId` | FK → BlogCategories, required | — |
| `Image` | `string?` | ≤512 | Relative path |
| `DisplayOrder` | `int` | ≥0 | — |
| `DisplayStatus` | `DisplayStatus` | `Draft`, `Published`, `Hidden` | Only Published is public |
| `Slug` | `string` | required, ≤300, unique | Public URL key |
| `Author` / `Category` | nav | required | — |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-35"></a>

## 8. Interactions

<a id="sec-36"></a>

### 8.1 Comment — `interactions.Comments`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `CommentId` (long) | PK, identity | — |
| `Body` | `string` | required, ≤1000 | Plain text, sanitized |
| `CourseId` | `CourseId?` | FK → Courses; exactly one target | — |
| `BlogPostId` | `BlogPostId?` | FK → BlogPosts; exactly one target | Domain enforces one of the two |
| `ParentId` | `CommentId?` | FK → Comments; same target as parent | Null = top-level |
| `AuthorId` | `UserId` | FK → Users, required | Taken from the cookie |
| `Course` / `BlogPost` / `Parent` / `Author` | nav | optional/required | — |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. Only the author deletes from the public site |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-37"></a>

### 8.2 FavoriteCourse — `interactions.FavoriteCourses`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `UserId` | `UserId` | PK part, FK → Users | Composite key |
| `CourseId` | `CourseId` | PK part, FK → Courses | Unique wishlist pair |
| `CreatedAt` | `DateTime` | UTC | — |
| `User` / `Course` | nav | required | — |

<a id="sec-38"></a>

## 9. Settings

<a id="sec-39"></a>

### 9.1 SiteSetting — `settings.SiteSettings`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `SiteSettingId` (long) | PK, identity | — |
| `Key` | `string` | required, ≤200, unique | e.g. `Home.HeroTitle` |
| `Value` | `string?` | ≤2000 | Stored as text; images store a path |
| `Group` | `SettingGroup` | `General`, `SEO`, `Contact`, `Home` | Admin edits one group per page |
| `DataType` | `SettingDataType` | `String`, … | Tells the editor how to render the value |
| `IsPublic` | `bool` | default false | Public rows may be cached for the site layout |
| `Description` | `string?` | ≤500 | Persian hint in the panel |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. 38 defaults are seeded |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-40"></a>

## 10. Content

<a id="sec-41"></a>

### 10.1 Faq — `content.Faqs`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `FaqId` (long) | PK, identity | — |
| `Title` | `string` | required, ≤200 | Question |
| `Description` | `string` | required, ≤2000 | Answer |
| `DisplayOrder` | `int` | ≥0 | Order on `/faq` |
| `IsActive` | `bool` | default true | Hidden when false |
| `IsDeleted` | `bool` (`boolean`) | not null, default false; excluded by the global query filter | Row is trashed but still stored. |
| `DeletedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Set with the flag by `MarkDeleted` or the interceptor |
| `DeletedBy` | `UserId?` (`uuid`) | nullable | Account that performed the soft delete; filled by the interceptor |
| `CreatedAt` | `DateTime` (`timestamp with time zone`) | required, UTC | Set by `AuditableEntityInterceptor` before insert; never by clients. |
| `CreatedBy` | `UserId?` (`uuid`) | nullable | Account that created the row; empty for system/seeded rows |
| `UpdatedAt` | `DateTime?` (`timestamp with time zone`) | nullable, UTC | Left empty on insert; stamped on the first real update |
| `UpdatedBy` | `UserId?` (`uuid`) | nullable | Account behind the latest update |

<a id="sec-45"></a>

## 11. Support

<a id="sec-46"></a>

### 11.1 TicketDepartment — `support.TicketDepartments`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `TicketDepartmentId` (long) | PK, identity | — |
| `Name` | `string` | required, ≤100, unique among live rows | Support unit title ("Technical support") |
| `Description` | `string?` | optional, ≤300 | Hint under the department picker |
| `IsActive` | `bool` | default true | An inactive department is hidden from the new-ticket form; its tickets stay valid |
| `DisplayOrder` | `int` | ≥0 | Order in the customer form and the panel |
| `Topics` / `Tickets` | 1:n navigation | — | Topics and tickets of this department |
| `IsDeleted` / `DeletedAt` / `DeletedBy` | — | soft delete | A department with an open ticket cannot be deleted |
| `CreatedAt` / `CreatedBy` / `UpdatedAt` / `UpdatedBy` | audit | — | Filled by `AuditableEntityInterceptor` |

<a id="sec-47"></a>

### 11.2 TicketTopic — `support.TicketTopics`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `TicketTopicId` (long) | PK, identity | — |
| `DepartmentId` | `TicketDepartmentId` (long) | required FK → `support.TicketDepartments` | Owning department |
| `Title` | `string` | required, ≤150, unique per department | Issue title |
| `Priority` | `TicketPriority` | `Low=1`, `Normal=2`, `High=3` | Copied onto a ticket at creation |
| `IsActive` | `bool` | default true | An inactive topic is hidden from creation and transfer |
| `DisplayOrder` | `int` | ≥0 | Order inside the department |
| `IsDeleted` / `DeletedAt` / `DeletedBy` | — | soft delete | A topic with an open ticket cannot be deleted |

<a id="sec-48"></a>

### 11.3 Ticket — `support.Tickets` (aggregate root)

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `TicketId` (Guid) | PK, generated in `Ticket.Create` | Route key: `/profile/tickets/{id:guid}` |
| `Number` | `long` | unique; sequence `support.TicketNumbers` from 1000 | Display and search only (`#1042`) |
| `UserId` | `UserId` (Guid) | required FK → `identity.Users` | Ticket owner |
| `DepartmentId` / `TopicId` | `TicketDepartmentId` / `TicketTopicId` | required FK | The topic always belongs to the current department |
| `Subject` | `string` | required, ≤200 | Sanitized plain text |
| `Priority` | `TicketPriority` | required | Snapshot of the topic priority; staff may override |
| `Status` | `TicketStatus` | `Open`, `Answered`, `CustomerReplied`, `Closed` | Changes only through domain methods |
| `LastMessageAt` | `DateTime` | required, UTC | Queue ordering key |
| `LastStaffReplyAt` | `DateTime?` | nullable | Time of the latest staff reply |
| `ClosedAt` / `ClosedBy` | `DateTime?` / `UserId?` | nullable | Check constraint: `(Status = 4) = (ClosedAt IS NOT NULL)` |
| `Messages` | `IReadOnlyCollection<TicketMessage>` | 1:n | Backed by the private `_messages` field |
| `IsDeleted` / `DeletedAt` / `DeletedBy` | — | soft delete | Panel only |

Domain methods: `Create`, `AddCustomerReply` (a customer reply reopens a closed ticket inside 7 days), `AddStaffReply`, `ChangeDepartment` (writes a system timeline message), `ChangePriority`, `Close`, `MarkDeleted` / `Restore`. `IsClosed`, `IsAwaitingStaff`, `IsAwaitingCustomer` and `CanBeReopenedAt` are computed and not stored.

<a id="sec-49"></a>

### 11.4 TicketMessage — `support.TicketMessages`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `TicketMessageId` (long) | PK, identity | — |
| `TicketId` | `TicketId` (Guid) | required FK, cascade | Owning ticket |
| `AuthorId` | `UserId` (Guid) | required FK → `identity.Users`, restrict | Author, or the staff member behind a system notice |
| `Type` | `TicketMessageType` | `Reply=1`, `System=2`, default `Reply` | `System` renders as a centered notice |
| `IsStaff` | `bool` | required | The customer view masks the staff name as "Whyland support" |
| `Body` | `string` | required, ≤4000 | Plain text; an empty body is refused |
| `Attachments` | `IReadOnlyCollection<TicketAttachment>` | 0 to 3 | Always empty on `System` |

Only the `Ticket` aggregate can create a message (`internal`). Messages are never edited or soft-deleted.

<a id="sec-50"></a>

### 11.5 TicketAttachment — `support.TicketAttachments`

| Field | Type | Constraints | Notes |
|---|---|---|---|
| `Id` | `TicketAttachmentId` (long) | PK, identity | Protected download key |
| `MessageId` | `TicketMessageId` (long) | required FK, cascade | Owning message |
| `FileName` | `string` | required, ≤256 | Display name after sanitizing |
| `StoragePath` | `string` | required, ≤512 | Server-generated storage key, never a physical path |
| `ContentType` | `string` | required, ≤128 | MIME verified from the file signature |
| `Size` | `long` | >0 | Default ceiling 5 MB (`Support:MaxAttachmentSizeBytes`) |

Attachments are served only from `/media/support/{attachmentId}` after the caller proves ticket ownership or holds `ticket.view`. A physical purge of the ticket also removes the files from disk.

<a id="sec-42"></a>

## 12. Enumerations

| Enum | Values |
|---|---|
| `DisplayStatus` | `Draft`, `Published`, `Hidden` |
| `DiscountType` | `None`, `Percentage`, `FixedAmount` |
| `CouponType` | `Percentage`, `FixedAmount` |
| `PaymentMethod` | `BankGateway`, `ZarinPal`, `SnappPay` |
| `PaymentStatus` | `Pending`, `Successful`, `Failed`, `Cancelled` |
| `OrderStatus` | `Pending`, `Paid`, `Cancelled`, `Failed` |
| `EpisodeWatchStatus` | `NotWatched`, `InProgress`, `Watched`, `Locked` |
| `Gender` | `Male`, `Female` |
| `OtpPurpose` | `Login`, `PasswordReset`, `PhoneBinding` |
| `SettingGroup` | `General`, `SEO`, `Contact`, `Home` |
| `SettingDataType` | `String`, … |
| `TicketPriority` | `Low=1`, `Normal=2`, `High=3` |
| `TicketStatus` | `Open=1`, `Answered=2`, `CustomerReplied=3`, `Closed=4` |
| `TicketMessageType` | `Reply=1`, `System=2` |

<a id="sec-43"></a>

## 13. Relationship summary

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

## 14. Mapping and query notes

- All mappings live in `Persistence/Configurations`; entities carry no data annotations.
- The soft-delete filter is applied automatically to every `ISoftDeletable` type in `OnModelCreating`.
- Wrapped keys restore provider value generation (`OnAdd`, identity for numeric keys).
- Dapper reads use the same identifier handlers registered at startup, so raw queries return the same domain types as EF Core.
- Uniqueness that is not a domain rule lives in the mapping: user phone/e-mail, provider pair, coupon code, course/post/category slug, invoice number, invoice-per-order and every join pair.
- The ticket number comes from the `support.TicketNumbers` sequence (starts at 1000); the route key stays the `TicketId`.
- Ticket indexes: `Number` (unique), `(UserId, LastMessageAt DESC)`, `(Status, Priority, LastMessageAt DESC)`, `DepartmentId`, `TopicId`, and `(TicketId, CreatedAt)` on messages.

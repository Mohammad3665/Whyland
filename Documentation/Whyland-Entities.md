[🇮🇷 Persian Version](./Whyland-Entities-fa.md)

# Whyland — Entity Reference

This document is extracted from the real code in `src/Whyland.Domain/Model` and the EF configurations.
Every entity is a table with four columns:

| Column | Meaning |
| --- | --- |
| **Field** | Domain property |
| **Type** | C# type / identifier type |
| **Limit** | Database column limit, required-ness, uniqueness, decimal precision |
| **Note** | Behavior, derived value, business rule, and any SRS deviation |

## Shared conventions (all entities)

Keys are **strongly typed `long`** values (PostgreSQL identity), not `Guid`; every aggregate has a
`readonly record struct` such as `CourseId(long Value)`.

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Id` | `TKey` (record struct over `long`) | PK, identity | from `BaseEntity<TKey>` |
| `CreatedAt` | `DateTime` | required, UTC | filled by `AuditableEntityInterceptor` |
| `CreatedBy` | `UserId?` | — | interceptor; never from the client |
| `UpdatedAt` | `DateTime?` | — | `null` until the first update |
| `UpdatedBy` | `UserId?` | — | interceptor |

Entities implementing `ISoftDeletable` add the three columns below (the global EF filter hides them;
the Trash pages read them with `IgnoreQueryFilters`):

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `IsDeleted` | `bool` | default `false` | global filter |
| `DeletedAt` | `DateTime?` | — | — |
| `DeletedBy` | `UserId?` | — | — |

---

## 1. User — `Identity/User`

The identity is the **phone number**, not the e-mail. There is no username. No soft delete.

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `FirstName` | `string` | required, ≤100 | — |
| `LastName` | `string` | required, ≤100 | — |
| `PhoneNumber` | `string?` | ≤20, unique index filtered on `IS NOT NULL` | sign-in and recovery identifier |
| `Email` | `string?` | ≤256, unique index filtered on `IS NOT NULL` | metadata only; cannot sign in |
| `PasswordHash` | `string?` | ≤512 | BCrypt; `null` = no password |
| `IsActive` | `bool` | indexed, default `true` | `false` blocks sign-in |
| `LastLoginAt` | `DateTime?` | — | — |
| `FailedLoginAttempts` | `int` | — | password lockout counter |
| `LockoutUntilUtc` | `DateTime?` | — | — |
| `Profile` | `UserProfile?` | one-to-one | — |
| `InstructorProfile` | `InstructorProfile?` | one-to-one | — |
| `UserRoles` | `ICollection<UserRole>` | — | the `User` role is assigned on creation |

## 2. UserProfile — `Identity/UserProfile`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK, unique index | one row per user |
| `BirthDate` | `DateOnly?` | — | from the People API or the form |
| `Gender` | `Gender?` | — | `Male` / `Female` |
| `Avatar` | `string?` | ≤256 | stored path |
| `AvatarIsUserChoice` | `bool` | default `false` | **deviation:** set when the owner uploads/removes a picture; Google then never changes it |

## 3. InstructorProfile — `Identity/InstructorProfile`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK, unique index | — |
| `ProfileImage` | `string?` | ≤256 | kept in sync with the user avatar |
| `Bio` | `string?` | ≤1000 | — |
| `Biography` | `string?` | ≤4000 | — |
| `Specialization` | `string?` | ≤200 | — |
| `Website` | `string?` | ≤256 | — |
| `LinkedIn` | `string?` | ≤256 | — |
| `Instagram` | `string?` | ≤256 | — |
| `ShebaNumber` | `string?` | ≤26 | — |
| `BankAccountNumber` | `string?` | ≤26 | — |
| `CourseInstructors` | `ICollection<CourseInstructor>` | — | — |

> **Deviation:** there is no `Address` field.

## 4. ExternalLogin — `Identity/ExternalLogin`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK, indexed | — |
| `Provider` | `string` | required, ≤100 | e.g. `Google` |
| `ProviderKey` | `string` | required, ≤256 | the Google `sub` |
| `CreatedAt` | `DateTime` | required | `(Provider, ProviderKey)` is **unique** |

## 5. Role — `Authorization/Role`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Name` | `string` | required, ≤100, unique filtered on `IsDeleted = false` | `SuperAdmin` / `Admin` / `Instructor` / `User` |
| `Title` | `string` | required, ≤100 | — |
| `IsSystem` | `bool` | — | system role |
| `UserRoles` | `ICollection<UserRole>` | — | — |
| `RolePermissions` | `ICollection<RolePermission>` | — | — |

## 6. Permission — `Authorization/Permission`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Name` | `string` | required, ≤100 | — |
| `Key` | `string` | required, ≤100, unique index | only from `Permissions.cs` (41 keys) |
| `IsSystem` | `bool` | default `true` | — |
| `RolePermissions` | `ICollection<RolePermission>` | — | — |

## 7. UserRole — `Authorization/UserRole`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | composite PK, FK | — |
| `RoleId` | `RoleId` | composite PK, FK | no duplicate assignment |
| `CreatedAt` | `DateTime` | required | — |

## 8. RolePermission — `Authorization/RolePermission`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `RoleId` | `RoleId` | composite PK, FK | — |
| `PermissionId` | `PermissionId` | composite PK, FK | — |
| `CreatedAt` | `DateTime` | required | — |

## 9. Category — `Catalog/Category`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Name` | `string` | required, ≤200 | — |
| `LatinName` | `string` | required, ≤200 | — |
| `DisplayOrder` | `int` | — | — |
| `ParentId` | `CategoryId?` | self-referencing FK | max depth 3, no self/circular parent |
| `IsActive` | `bool` | — | inactive categories cannot be picked for new courses |
| `Children` | `ICollection<Category>` | — | internal `MaxChildren = 3` rule (deviation) |

## 10. Course — `Catalog/Course`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Name` | `string` | required, ≤200 | — |
| `LatinName` | `string` | required, ≤200 | — |
| `ShortDescription` | `string` | required, ≤500 | — |
| `Description` | `string?` | no column cap | HTML |
| `Slug` | `string` | required, ≤300, unique filtered on `IsDeleted = false` | — |
| `MainImage` | `string?` | ≤512 | — |
| `Price` | `decimal?` | `numeric(18,2)` | **`null` = free** |
| `DiscountType` | `DiscountType` | — | None/Percentage/FixedAmount |
| `DiscountValue` | `decimal?` | `numeric(18,2)` | — |
| `IsSaleActive` | `bool` | — | independent of display status |
| `DisplayStatus` | `DisplayStatus` | indexed | Draft/Published/Hidden |
| `IsFeatured` / `IsAmazing` | `bool` | indexed | — |
| `IsFree` / `IsPaid` | `bool` | derived (no column) | based on `Price` |
| `GetEffectivePrice()` | `decimal` | — | the single place that applies the discount |

> **Deviation:** `IntroductionVideo`, `TotalDurationMinutes` and `ProgressPercentage` do not exist.

## 11. CourseCategory — `Catalog/CourseCategory`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | composite PK, FK | — |
| `CategoryId` | `CategoryId` | composite PK, FK | no duplicates |

## 12. CourseInstructor — `Catalog/CourseInstructor`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | composite PK, FK | — |
| `InstructorProfileId` | `InstructorProfileId` | composite PK, FK | **not `UserId`** |

## 13. CourseSection — `Catalog/CourseSection`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | FK, index `(CourseId, DisplayOrder)` | — |
| `Title` | `string` | required, ≤200 | — |
| `DisplayOrder` | `int` | — | display order |
| `Episodes` | `ICollection<Episode>` | — | — |

## 14. Episode — `Catalog/Episode`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `SectionId` | `CourseSectionId` | FK, index `(SectionId, DisplayOrder)` | — |
| `Title` | `string` | required, ≤200 | — |
| `Description` | `string?` | no column cap (domain rule 2000) | — |
| `Video` | `string?` | ≤1024 | stored MP4 key **or** an external HTTP(S) URL |
| `Duration` | `TimeSpan?` | max 24 hours | — |
| `IsFree` | `bool` | — | public preview |
| `DisplayOrder` | `int` | — | — |
| `HasExternalVideo` | `bool` | derived | — |
| `Attachments` | `ICollection<EpisodeAttachment>` | — | — |

> **Deviation:** external video URLs were added.

## 15. EpisodeAttachment — `Catalog/EpisodeAttachment`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `EpisodeId` | `EpisodeId` | FK | — |
| `FileName` | `string` | required, ≤256 | display/download name |
| `StoragePath` | `string` | required, ≤512 | storage key |
| `ContentType` | `string` | required, ≤128 | — |
| `Size` | `long` | — | bytes |

## 16. UserEpisodeProgress — `Learning/UserEpisodeProgress`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | composite PK, FK | — |
| `EpisodeId` | `EpisodeId` | composite PK, FK | — |
| `Status` | `EpisodeWatchStatus` | — | NotWatched/InProgress/Watched/Locked |
| `LastWatchedPosition` | `TimeSpan?` | — | — |
| `FirstWatchedAt` | `DateTime?` | — | — |
| `CompletedAt` | `DateTime?` | — | — |
| `LastWatchedAt` | `DateTime?` | — | — |

> **State:** entity only; no command/query records progress or computes `Locked` yet.

## 17. CourseFaq — `Catalog/CourseFaq`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | FK, index `(CourseId, DisplayOrder)` | — |
| `Title` | `string` | required, ≤200 | — |
| `Description` | `string` | required, no column cap (domain rule 2000) | — |
| `DisplayOrder` | `int` | — | — |
| `IsActive` | `bool` | default `true` | — |

## 18. FavoriteCourse — `Interactions/FavoriteCourse`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | composite PK, FK | — |
| `CourseId` | `CourseId` | composite PK, FK | no duplicates |
| `CreatedAt` | `DateTime` | required | — |

## 19. UserCourse — `Learning/UserCourse`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | composite PK, FK | — |
| `CourseId` | `CourseId` | composite PK, FK | — |
| `OrderId` | `OrderId` | FK | — |
| `PurchasedAt` | `DateTime` | required | — |

> **State:** the entity is ready but nothing writes it, because no payment flow exists.

## 20. Coupon — `Commerce/Coupon`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Code` | `string` | required, ≤50, unique filtered on `IsDeleted = false` | case-insensitive comparison in Application |
| `Type` | `CouponType` | — | Percentage/FixedAmount |
| `Value` | `decimal` | `numeric(18,2)` | — |
| `MinOrderAmount` | `decimal?` | `numeric(18,2)` | — |
| `UsageLimit` | `int?` | — | `null` = unlimited |
| `UsedCount` | `int` | — | read-only for admins |
| `StartDate` / `EndDate` | `DateTime` | indexed | `Start < End` |
| `IsActive` | `bool` | default `true` | — |

> **State:** no query/command or DB-backed page.

## 21. Order — `Commerce/Order`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK, indexed | — |
| `TotalAmount` | `decimal` | `numeric(18,2)` | payable amount |
| `Status` | `OrderStatus` | indexed | Pending/Paid/Cancelled/Failed |
| `PaidAt` | `DateTime?` | — | — |
| `ExpiresAt` | `DateTime?` | — | pending expiry |
| `CouponId` | `CouponId?` | FK, indexed | — |
| `CouponDiscountAmount` | `decimal` | `numeric(18,2)` | — |
| `OrderItems` | `ICollection<OrderItem>` | — | — |
| `Payments` | `ICollection<Payment>` | — | — |

## 22. OrderItem — `Commerce/OrderItem`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `OrderId` | `OrderId` | FK, indexed | — |
| `CourseId` | `CourseId` | FK, indexed | — |
| `Quantity` | `int` | — | — |
| `UnitPrice` | `decimal` | `numeric(18,2)` | purchase-time snapshot |
| `TotalPrice` | `decimal` | `numeric(18,2)` | — |

## 23. Payment — `Commerce/Payment`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `OrderId` | `OrderId` | FK, indexed | — |
| `PaymentMethod` | `PaymentMethod` | — | BankGateway/ZarinPal/SnappPay |
| `Amount` | `decimal` | `numeric(18,2)` | — |
| `Status` | `PaymentStatus` | indexed | Pending/Successful/Failed/Cancelled |
| `TrackingNumber` | `string?` | ≤100, unique index | — |
| `PaidAt` | `DateTime?` | — | — |

## 24. Invoice — `Commerce/Invoice`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `InvoiceNumber` | `string` | required, ≤50, unique filtered on `IsDeleted = false` | — |
| `InvoiceDate` | `DateTime` | required | — |
| `OrderId` / `PaymentId` / `UserId` | identifiers | FK, indexed | — |
| `CustomerName` | `string` | required, ≤200 | snapshot |
| `CustomerPhone` | `string` | required, ≤20 | snapshot |
| `CustomerEmail` | `string` | required, ≤256 | snapshot |
| `Subtotal` | `decimal` | `numeric(18,2)` | — |
| `Discount` | `decimal` | `numeric(18,2)` | course discounts |
| `CouponCode` | `string?` | ≤50 | snapshot |
| `CouponDiscount` | `decimal` | `numeric(18,2)` | — |
| `Tax` | `decimal` | `numeric(18,2)` | — |
| `FinalAmount` | `decimal` | `numeric(18,2)` | — |
| `PaymentStatus` | `PaymentStatus` | — | status snapshot |
| `Items` | `IReadOnlyCollection<InvoiceItem>` | — | read-only |

## 25. InvoiceItem — `Commerce/InvoiceItem`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `InvoiceId` | `InvoiceId` | FK, indexed | — |
| `CourseId` | `CourseId` | FK, indexed | — |
| `ProductName` | `string` | required, ≤200 | course-name snapshot |
| `Quantity` | `int` | — | — |
| `UnitPrice` | `decimal` | `numeric(18,2)` | — |
| `Discount` | `decimal` | `numeric(18,2)` | — |
| `TotalPrice` | `decimal` | `numeric(18,2)` | — |

> **Commerce state (20–25):** all Domain only. The Redis cart, order creation, payment handling,
> invoice issuance and PDF rendering are unimplemented.

## 26. BlogCategory — `Blog/BlogCategory`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Name` | `string` | required, ≤200 | — |
| `LatinName` | `string` | required, ≤200 | — |
| `Slug` | `string` | required, ≤300, unique filtered on `IsDeleted = false` | — |
| `DisplayOrder` | `int` | index `(ParentId, DisplayOrder)` | — |
| `ParentId` | `BlogCategoryId?` | self-referencing FK | no self/circular parent |
| `IsActive` | `bool` | — | — |
| `BlogPosts` | `ICollection<BlogPost>` | — | — |

## 27. BlogPost — `Blog/BlogPost`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Title` | `string` | required, ≤200 | — |
| `ShortDescription` | `string` | required, ≤500 | — |
| `Content` | `string` | required, no column cap | HTML |
| `AuthorId` | `UserId` | FK, `Restrict` | the author cannot be deleted |
| `CategoryId` | `BlogCategoryId` | FK, indexed | — |
| `Image` | `string?` | ≤512 | — |
| `DisplayOrder` | `int` | index `(CategoryId, DisplayOrder)` | — |
| `DisplayStatus` | `DisplayStatus` | indexed | Draft/Published/Hidden |
| `Slug` | `string` | required, ≤300, unique filtered on `IsDeleted = false` | — |

## 28. Faq — `Content/Faq`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Title` | `string` | required, ≤200 | — |
| `Description` | `string` | required, ≤2000 | — |
| `DisplayOrder` | `int` | indexed | — |
| `IsActive` | `bool` | — | — |

## 29. SiteSetting — `Settings/SiteSetting`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `Key` | `string` | required, ≤200, unique filtered on `IsDeleted = false` | — |
| `Value` | `string?` | ≤2000 | interpreted by `DataType` |
| `Group` | `SettingGroup` | indexed | General/SEO/Contact |
| `DataType` | `SettingDataType` | — | String/Integer/Boolean/Decimal/Json |
| `IsPublic` | `bool` | — | readable by the public site |
| `Description` | `string?` | ≤500 | — |

> **State:** not seeded and has no query/command; the three admin settings pages are shells.

## 30. OtpRequest — `Identity/OtpRequest`

| Field | Type | Limit | Note |
| --- | --- | --- | --- |
| `PhoneNumber` | `string` | required, ≤20, index `(PhoneNumber, ExpiresAt)` | — |
| `CodeHash` | `string` | required, ≤256 | never plaintext |
| `AttemptCount` | `int` | — | — |
| `MaxAttempts` | `int` | — | from the `Auth` configuration |
| `ExpiresAt` | `DateTime` | required | — |
| `IsUsed` | `bool` | — | single use |
| `Purpose` | `OtpPurpose` | index `(PhoneNumber, Purpose, CreatedAt)` | Login/PhoneBinding/PasswordReset |

---

## Removed entities and concepts without a table

| Item | State | Note |
| --- | --- | --- |
| `PasswordResetToken` | removed | recovery uses an OTP with purpose `PasswordReset` |
| `SmsTemplate` | not a DB entity | in-memory inside `Whyland.Sms` |
| `Cart` / `CartItem` | does not exist | the Redis cart (s9.3) is not implemented |

## Enums

| Enum | Values |
| --- | --- |
| `DiscountType` | None, Percentage, FixedAmount |
| `DisplayStatus` | Draft, Published, Hidden |
| `Gender` | Male, Female |
| `EpisodeWatchStatus` | NotWatched, InProgress, Watched, Locked |
| `CouponType` | Percentage, FixedAmount |
| `OrderStatus` | Pending, Paid, Cancelled, Failed |
| `PaymentMethod` | BankGateway, ZarinPal, SnappPay |
| `PaymentStatus` | Pending, Successful, Failed, Cancelled |
| `OtpPurpose` | Login, PhoneBinding, PasswordReset |
| `SettingGroup` | General, SEO, Contact |
| `SettingDataType` | String, Integer, Boolean, Decimal, Json |

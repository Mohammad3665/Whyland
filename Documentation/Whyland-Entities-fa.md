[🇬🇧 English Version](./Whyland-Entities.md)

# موجودیت‌های (Entities) پروژه Whyland

این سند از کد واقعی `src/Whyland.Domain/Model` و Configurationهای EF استخراج شده است. هر موجودیت
یک جدول با چهار ستون دارد:

| ستون | معنی |
| --- | --- |
| **فیلد** | نام property در Domain |
| **نوع** | نوع C# / نوع شناسه |
| **محدودیت** | سقف ستون در دیتابیس، الزامی‌بودن، یکتایی، دقت اعشار |
| **نکته** | رفتار، مقدار مشتق، قاعدهٔ کسب‌وکار و هر انحراف از SRS |

## قواعد مشترک (در همهٔ موجودیت‌ها)

کلیدها **Strongly-Typed و `long`** هستند (PostgreSQL identity)، نه `Guid`؛ هر Aggregate یک
`readonly record struct` مثل `CourseId(long Value)` دارد.

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Id` | `TKey` (record struct روی `long`) | PK، identity | از `BaseEntity<TKey>` |
| `CreatedAt` | `DateTime` | الزامی، UTC | با `AuditableEntityInterceptor` پر می‌شود |
| `CreatedBy` | `UserId?` | — | interceptor؛ هرگز از کلاینت |
| `UpdatedAt` | `DateTime?` | — | تا اولین ویرایش `null` |
| `UpdatedBy` | `UserId?` | — | interceptor |

موجودیت‌های دارای `ISoftDeletable` سه ستون زیر را هم دارند (فیلتر سراسری EF آن‌ها را پنهان می‌کند و
صفحهٔ Trash با `IgnoreQueryFilters` می‌خواند):

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `IsDeleted` | `bool` | پیش‌فرض `false` | فیلتر سراسری |
| `DeletedAt` | `DateTime?` | — | — |
| `DeletedBy` | `UserId?` | — | — |

---

## 1. User — `Identity/User`

هویت با **شمارهٔ تلفن** است، نه ایمیل. نام کاربری وجود ندارد. Soft Delete ندارد.

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `FirstName` | `string` | الزامی، ≤۱۰۰ | — |
| `LastName` | `string` | الزامی، ≤۱۰۰ | — |
| `PhoneNumber` | `string?` | ≤۲۰، ایندکس یکتا با فیلتر `IS NOT NULL` | شناسهٔ ورود و بازیابی |
| `Email` | `string?` | ≤۲۵۶، ایندکس یکتا با فیلتر `IS NOT NULL` | فقط متادیتا؛ ورود با آن ممکن نیست |
| `PasswordHash` | `string?` | ≤۵۱۲ | BCrypt؛ `null` یعنی حساب بدون رمز |
| `IsActive` | `bool` | ایندکس‌دار، پیش‌فرض `true` | `false` ورود را می‌بندد |
| `LastLoginAt` | `DateTime?` | — | — |
| `FailedLoginAttempts` | `int` | — | شمارندهٔ قفل رمز |
| `LockoutUntilUtc` | `DateTime?` | — | — |
| `Profile` | `UserProfile?` | یک‌به‌یک | — |
| `InstructorProfile` | `InstructorProfile?` | یک‌به‌یک | — |
| `UserRoles` | `ICollection<UserRole>` | — | حداقل نقش `User` در ساخت |

## 2. UserProfile — `Identity/UserProfile`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK، ایندکس یکتا | یک ردیف برای هر کاربر |
| `BirthDate` | `DateOnly?` | — | از People API یا فرم |
| `Gender` | `Gender?` | — | `Male` / `Female` |
| `Avatar` | `string?` | ≤۲۵۶ | مسیر ذخیره‌شده |
| `AvatarIsUserChoice` | `bool` | پیش‌فرض `false` | **انحراف:** وقتی کاربر آپلود/حذف کند true می‌شود و Google دیگر تغییرش نمی‌دهد |

## 3. InstructorProfile — `Identity/InstructorProfile`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK، ایندکس یکتا | — |
| `ProfileImage` | `string?` | ≤۲۵۶ | با آواتار کاربر سینک می‌شود |
| `Bio` | `string?` | ≤۱۰۰۰ | — |
| `Biography` | `string?` | ≤۴۰۰۰ | — |
| `Specialization` | `string?` | ≤۲۰۰ | — |
| `Website` | `string?` | ≤۲۵۶ | — |
| `LinkedIn` | `string?` | ≤۲۵۶ | — |
| `Instagram` | `string?` | ≤۲۵۶ | — |
| `ShebaNumber` | `string?` | ≤۲۶ | — |
| `BankAccountNumber` | `string?` | ≤۲۶ | — |
| `CourseInstructors` | `ICollection<CourseInstructor>` | — | — |

> **انحراف:** `Address` وجود ندارد.

## 4. ExternalLogin — `Identity/ExternalLogin`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK، ایندکس‌دار | — |
| `Provider` | `string` | الزامی، ≤۱۰۰ | مثلاً `Google` |
| `ProviderKey` | `string` | الزامی، ≤۲۵۶ | `sub` گوگل |
| `CreatedAt` | `DateTime` | الزامی | جفت `(Provider, ProviderKey)` **یکتا** |

## 5. Role — `Authorization/Role`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Name` | `string` | الزامی، ≤۱۰۰، یکتا با فیلتر `IsDeleted = false` | `SuperAdmin` / `Admin` / `Instructor` / `User` |
| `Title` | `string` | الزامی، ≤۱۰۰ | — |
| `IsSystem` | `bool` | — | نقش سیستمی |
| `UserRoles` | `ICollection<UserRole>` | — | — |
| `RolePermissions` | `ICollection<RolePermission>` | — | — |

## 6. Permission — `Authorization/Permission`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Name` | `string` | الزامی، ≤۱۰۰ | — |
| `Key` | `string` | الزامی، ≤۱۰۰، ایندکس یکتا | فقط از `Permissions.cs` (۴۱ کلید) |
| `IsSystem` | `bool` | پیش‌فرض `true` | — |
| `RolePermissions` | `ICollection<RolePermission>` | — | — |

## 7. UserRole — `Authorization/UserRole`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | PK مرکب، FK | — |
| `RoleId` | `RoleId` | PK مرکب، FK | بدون تخصیص تکراری |
| `CreatedAt` | `DateTime` | الزامی | — |

## 8. RolePermission — `Authorization/RolePermission`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `RoleId` | `RoleId` | PK مرکب، FK | — |
| `PermissionId` | `PermissionId` | PK مرکب، FK | — |
| `CreatedAt` | `DateTime` | الزامی | — |

## 9. Category — `Catalog/Category`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Name` | `string` | الزامی، ≤۲۰۰ | — |
| `LatinName` | `string` | الزامی، ≤۲۰۰ | — |
| `DisplayOrder` | `int` | — | — |
| `ParentId` | `CategoryId?` | FK خودارجاع | حداکثر عمق ۳، بدون والد خود/دایره |
| `IsActive` | `bool` | — | دستهٔ غیرفعال برای دورهٔ جدید انتخابی نیست |
| `Children` | `ICollection<Category>` | — | سقف داخلی `MaxChildren = 3` (انحراف) |

## 10. Course — `Catalog/Course`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Name` | `string` | الزامی، ≤۲۰۰ | — |
| `LatinName` | `string` | الزامی، ≤۲۰۰ | — |
| `ShortDescription` | `string` | الزامی، ≤۵۰۰ | — |
| `Description` | `string?` | بدون سقف ستون | HTML |
| `Slug` | `string` | الزامی، ≤۳۰۰، یکتا با فیلتر `IsDeleted = false` | — |
| `MainImage` | `string?` | ≤۵۱۲ | — |
| `Price` | `decimal?` | `numeric(18,2)` | **`null` = رایگان** |
| `DiscountType` | `DiscountType` | — | None/Percentage/FixedAmount |
| `DiscountValue` | `decimal?` | `numeric(18,2)` | — |
| `IsSaleActive` | `bool` | — | مستقل از وضعیت نمایش |
| `DisplayStatus` | `DisplayStatus` | ایندکس‌دار | Draft/Published/Hidden |
| `IsFeatured` / `IsAmazing` | `bool` | ایندکس‌دار | — |
| `IsFree` / `IsPaid` | `bool` | مشتق (بدون ستون) | بر اساس `Price` |
| `GetEffectivePrice()` | `decimal` | — | نقطهٔ مرکزی قیمت پس از تخفیف |

> **انحراف:** `IntroductionVideo`، `TotalDurationMinutes` و `ProgressPercentage` وجود ندارند.

## 11. CourseCategory — `Catalog/CourseCategory`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | PK مرکب، FK | — |
| `CategoryId` | `CategoryId` | PK مرکب، FK | بدون تکرار |

## 12. CourseInstructor — `Catalog/CourseInstructor`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | PK مرکب، FK | — |
| `InstructorProfileId` | `InstructorProfileId` | PK مرکب، FK | **نه `UserId`** |

## 13. CourseSection — `Catalog/CourseSection`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | FK، ایندکس `(CourseId, DisplayOrder)` | — |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `DisplayOrder` | `int` | — | ترتیب نمایش |
| `Episodes` | `ICollection<Episode>` | — | — |

## 14. Episode — `Catalog/Episode`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `SectionId` | `CourseSectionId` | FK، ایندکس `(SectionId, DisplayOrder)` | — |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `Description` | `string?` | بدون سقف ستون (قاعدهٔ دامنه ۲۰۰۰) | — |
| `Video` | `string?` | ≤۱۰۲۴ | مسیر MP4 ذخیره‌شده یا URL خارجی HTTP(S) |
| `Duration` | `TimeSpan?` | حداکثر ۲۴ ساعت | — |
| `IsFree` | `bool` | — | پیش‌نمایش عمومی |
| `DisplayOrder` | `int` | — | — |
| `HasExternalVideo` | `bool` | مشتق | — |
| `Attachments` | `ICollection<EpisodeAttachment>` | — | — |

> **انحراف:** پشتیبانی از ویدیوی خارجی اضافه شده است.

## 15. EpisodeAttachment — `Catalog/EpisodeAttachment`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `EpisodeId` | `EpisodeId` | FK | — |
| `FileName` | `string` | الزامی، ≤۲۵۶ | نام نمایشی/دانلود |
| `StoragePath` | `string` | الزامی، ≤۵۱۲ | کلید ذخیره‌سازی |
| `ContentType` | `string` | الزامی، ≤۱۲۸ | — |
| `Size` | `long` | — | بایت |

## 16. UserEpisodeProgress — `Learning/UserEpisodeProgress`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | PK مرکب، FK | — |
| `EpisodeId` | `EpisodeId` | PK مرکب، FK | — |
| `Status` | `EpisodeWatchStatus` | — | NotWatched/InProgress/Watched/Locked |
| `LastWatchedPosition` | `TimeSpan?` | — | — |
| `FirstWatchedAt` | `DateTime?` | — | — |
| `CompletedAt` | `DateTime?` | — | — |
| `LastWatchedAt` | `DateTime?` | — | — |

> **وضعیت:** فقط موجودیت؛ هیچ Command/Query برای ثبت پیشرفت یا محاسبهٔ `Locked` وجود ندارد.

## 17. CourseFaq — `Catalog/CourseFaq`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `CourseId` | `CourseId` | FK، ایندکس `(CourseId, DisplayOrder)` | — |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `Description` | `string` | الزامی، بدون سقف ستون (قاعدهٔ دامنه ۲۰۰۰) | — |
| `DisplayOrder` | `int` | — | — |
| `IsActive` | `bool` | پیش‌فرض `true` | — |

## 18. FavoriteCourse — `Interactions/FavoriteCourse`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | PK مرکب، FK | — |
| `CourseId` | `CourseId` | PK مرکب، FK | بدون تکرار |
| `CreatedAt` | `DateTime` | الزامی | — |

## 19. UserCourse — `Learning/UserCourse`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | PK مرکب، FK | — |
| `CourseId` | `CourseId` | PK مرکب، FK | — |
| `OrderId` | `OrderId` | FK | — |
| `PurchasedAt` | `DateTime` | الزامی | — |

> **وضعیت:** موجودیت آماده است ولی چیزی آن را پر نمی‌کند، چون پرداخت وجود ندارد.

## 20. Coupon — `Commerce/Coupon`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Code` | `string` | الزامی، ≤۵۰، یکتا با فیلتر `IsDeleted = false` | مقایسهٔ بدون حساسیت به حروف در Application |
| `Type` | `CouponType` | — | Percentage/FixedAmount |
| `Value` | `decimal` | `numeric(18,2)` | — |
| `MinOrderAmount` | `decimal?` | `numeric(18,2)` | — |
| `UsageLimit` | `int?` | — | `null` = بدون سقف |
| `UsedCount` | `int` | — | فقط‌خواندنی برای ادمین |
| `StartDate` / `EndDate` | `DateTime` | ایندکس‌دار | `Start < End` |
| `IsActive` | `bool` | پیش‌فرض `true` | — |

> **وضعیت:** هیچ Query/Command یا صفحهٔ متصل به دیتابیس ندارد.

## 21. Order — `Commerce/Order`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `UserId` | `UserId` | FK، ایندکس‌دار | — |
| `TotalAmount` | `decimal` | `numeric(18,2)` | مبلغ قابل پرداخت |
| `Status` | `OrderStatus` | ایندکس‌دار | Pending/Paid/Cancelled/Failed |
| `PaidAt` | `DateTime?` | — | — |
| `ExpiresAt` | `DateTime?` | — | انقضای Pending |
| `CouponId` | `CouponId?` | FK، ایندکس‌دار | — |
| `CouponDiscountAmount` | `decimal` | `numeric(18,2)` | — |
| `OrderItems` | `ICollection<OrderItem>` | — | — |
| `Payments` | `ICollection<Payment>` | — | — |

## 22. OrderItem — `Commerce/OrderItem`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `OrderId` | `OrderId` | FK، ایندکس‌دار | — |
| `CourseId` | `CourseId` | FK، ایندکس‌دار | — |
| `Quantity` | `int` | — | — |
| `UnitPrice` | `decimal` | `numeric(18,2)` | snapshot زمان خرید |
| `TotalPrice` | `decimal` | `numeric(18,2)` | — |

## 23. Payment — `Commerce/Payment`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `OrderId` | `OrderId` | FK، ایندکس‌دار | — |
| `PaymentMethod` | `PaymentMethod` | — | BankGateway/ZarinPal/SnappPay |
| `Amount` | `decimal` | `numeric(18,2)` | — |
| `Status` | `PaymentStatus` | ایندکس‌دار | Pending/Successful/Failed/Cancelled |
| `TrackingNumber` | `string?` | ≤۱۰۰، ایندکس یکتا | — |
| `PaidAt` | `DateTime?` | — | — |

## 24. Invoice — `Commerce/Invoice`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `InvoiceNumber` | `string` | الزامی، ≤۵۰، یکتا با فیلتر `IsDeleted = false` | — |
| `InvoiceDate` | `DateTime` | الزامی | — |
| `OrderId` / `PaymentId` / `UserId` | شناسه‌ها | FK، ایندکس‌دار | — |
| `CustomerName` | `string` | الزامی، ≤۲۰۰ | snapshot |
| `CustomerPhone` | `string` | الزامی، ≤۲۰ | snapshot |
| `CustomerEmail` | `string` | الزامی، ≤۲۵۶ | snapshot |
| `Subtotal` | `decimal` | `numeric(18,2)` | — |
| `Discount` | `decimal` | `numeric(18,2)` | تخفیف دوره‌ها |
| `CouponCode` | `string?` | ≤۵۰ | snapshot |
| `CouponDiscount` | `decimal` | `numeric(18,2)` | — |
| `Tax` | `decimal` | `numeric(18,2)` | — |
| `FinalAmount` | `decimal` | `numeric(18,2)` | — |
| `PaymentStatus` | `PaymentStatus` | — | snapshot وضعیت |
| `Items` | `IReadOnlyCollection<InvoiceItem>` | — | فقط‌خواندنی |

## 25. InvoiceItem — `Commerce/InvoiceItem`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `InvoiceId` | `InvoiceId` | FK، ایندکس‌دار | — |
| `CourseId` | `CourseId` | FK، ایندکس‌دار | — |
| `ProductName` | `string` | الزامی، ≤۲۰۰ | snapshot نام دوره |
| `Quantity` | `int` | — | — |
| `UnitPrice` | `decimal` | `numeric(18,2)` | — |
| `Discount` | `decimal` | `numeric(18,2)` | — |
| `TotalPrice` | `decimal` | `numeric(18,2)` | — |

> **وضعیت تجارت (۲۰ تا ۲۵):** همه Domain هستند؛ سبد Redis، ساخت سفارش، پرداخت، صدور فاکتور و PDF
> پیاده‌سازی نشده‌اند.

## 26. BlogCategory — `Blog/BlogCategory`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Name` | `string` | الزامی، ≤۲۰۰ | — |
| `LatinName` | `string` | الزامی، ≤۲۰۰ | — |
| `Slug` | `string` | الزامی، ≤۳۰۰، یکتا با فیلتر `IsDeleted = false` | — |
| `DisplayOrder` | `int` | ایندکس `(ParentId, DisplayOrder)` | — |
| `ParentId` | `BlogCategoryId?` | FK خودارجاع | بدون والد خود/دایره |
| `IsActive` | `bool` | — | — |
| `BlogPosts` | `ICollection<BlogPost>` | — | — |

## 27. BlogPost — `Blog/BlogPost`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `ShortDescription` | `string` | الزامی، ≤۵۰۰ | — |
| `Content` | `string` | الزامی، بدون سقف ستون | HTML |
| `AuthorId` | `UserId` | FK، `Restrict` | نویسنده حذف نمی‌شود |
| `CategoryId` | `BlogCategoryId` | FK، ایندکس‌دار | — |
| `Image` | `string?` | ≤۵۱۲ | — |
| `DisplayOrder` | `int` | ایندکس `(CategoryId, DisplayOrder)` | — |
| `DisplayStatus` | `DisplayStatus` | ایندکس‌دار | Draft/Published/Hidden |
| `Slug` | `string` | الزامی، ≤۳۰۰، یکتا با فیلتر `IsDeleted = false` | — |

## 28. Faq — `Content/Faq`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Title` | `string` | الزامی، ≤۲۰۰ | — |
| `Description` | `string` | الزامی، ≤۲۰۰۰ | — |
| `DisplayOrder` | `int` | ایندکس‌دار | — |
| `IsActive` | `bool` | — | — |

## 29. SiteSetting — `Settings/SiteSetting`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `Key` | `string` | الزامی، ≤۲۰۰، یکتا با فیلتر `IsDeleted = false` | — |
| `Value` | `string?` | ≤۲۰۰۰ | بر اساس `DataType` تفسیر می‌شود |
| `Group` | `SettingGroup` | ایندکس‌دار | General/SEO/Contact |
| `DataType` | `SettingDataType` | — | String/Integer/Boolean/Decimal/Json |
| `IsPublic` | `bool` | — | قابل خواندن برای سایت عمومی |
| `Description` | `string?` | ≤۵۰۰ | — |

> **وضعیت:** Seed نمی‌شود و Query/Command ندارد؛ سه صفحهٔ تنظیمات ادمین پوسته‌اند.

## 30. OtpRequest — `Identity/OtpRequest`

| فیلد | نوع | محدودیت | نکته |
| --- | --- | --- | --- |
| `PhoneNumber` | `string` | الزامی، ≤۲۰، ایندکس `(PhoneNumber, ExpiresAt)` | — |
| `CodeHash` | `string` | الزامی، ≤۲۵۶ | هرگز plaintext |
| `AttemptCount` | `int` | — | — |
| `MaxAttempts` | `int` | — | از پیکربندی `Auth` |
| `ExpiresAt` | `DateTime` | الزامی | — |
| `IsUsed` | `bool` | — | یک‌بارمصرف |
| `Purpose` | `OtpPurpose` | ایندکس `(PhoneNumber, Purpose, CreatedAt)` | Login/PhoneBinding/PasswordReset |

---

## حذف‌شده‌ها و مفاهیم بدون موجودیت

| مورد | وضعیت | نکته |
| --- | --- | --- |
| `PasswordResetToken` | حذف شد | بازیابی با OTP از نوع `PasswordReset` |
| `SmsTemplate` | موجودیت DB نیست | In-Memory در سرویس `Whyland.Sms` |
| `Cart` / `CartItem` | وجود ندارد | سبد Redis (s9.3) پیاده نشده است |

## Enumها

| Enum | مقادیر |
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

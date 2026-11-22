-- ============================================================================
-- Whyland — development seed data (commerce + catalogue)
--
-- Inserts a small, realistic data set so the storefront features can be exercised
-- locally: two instructors, six categories, sixteen published courses with sections
-- and episodes, a test customer with favorites, purchases, payments and invoices,
-- plus two coupons for the upcoming coupon work.
--
-- Safe to run more than once: every insert is guarded by the natural key of the row.
--
-- Run it (Postgres container of compose.yaml):
--   docker exec -i whyland-postgres-1 psql -U postgres -d whyland -v ON_ERROR_STOP=1 < scripts/dev-seed.sql
--
-- Test customer sign-in (phone + password):
--   phone:    09121234567
--   password: Test@12345
-- ============================================================================

BEGIN;

-- bcrypt hashing for the test customer's password. BCrypt.Net verifies the $2a$ form
-- pgcrypto writes, so the account signs in through the normal password flow.
CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- ----------------------------------------------------------------------------
-- Instructors
-- ----------------------------------------------------------------------------
INSERT INTO identity."Users" ("Id", "FirstName", "LastName", "PhoneNumber", "Email",
                              "IsActive", "FailedLoginAttempts", "CreatedAt")
VALUES
    ('b1111111-1111-4111-8111-111111111111', 'سارا', 'احمدی', '09121110001', 'sara@whyland.local', TRUE, 0, now() - interval '120 days'),
    ('b2222222-2222-4222-8222-222222222222', 'مهدی', 'رضایی', '09121110002', 'mehdi@whyland.local', TRUE, 0, now() - interval '110 days')
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO identity."UserProfiles" ("Id", "UserId", "AvatarIsUserChoice", "CreatedAt")
VALUES
    ('c1111111-1111-4111-8111-111111111111', 'b1111111-1111-4111-8111-111111111111', FALSE, now()),
    ('c2222222-2222-4222-8222-222222222222', 'b2222222-2222-4222-8222-222222222222', FALSE, now())
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO identity."InstructorProfiles" ("Id", "UserId", "Bio", "Specialization", "CreatedAt")
VALUES
    ('f1111111-1111-4111-8111-111111111111', 'b1111111-1111-4111-8111-111111111111',
     'مدرس برنامه‌نویسی وب با بیش از ده سال تجربه.', 'برنامه‌نویسی وب', now()),
    ('f2222222-2222-4222-8222-222222222222', 'b2222222-2222-4222-8222-222222222222',
     'مدرس طراحی رابط کاربری و تجربهٔ کاربری.', 'طراحی محصول', now())
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO identity."UserRoles" ("UserId", "RoleId", "CreatedAt")
SELECT u."Id", r."Id", now()
FROM identity."Users" u
JOIN identity."Roles" r ON r."Name" = 'Instructor' AND r."IsDeleted" = FALSE
WHERE u."Id" IN ('b1111111-1111-4111-8111-111111111111', 'b2222222-2222-4222-8222-222222222222')
ON CONFLICT ("UserId", "RoleId") DO NOTHING;

-- ----------------------------------------------------------------------------
-- Test customer
-- ----------------------------------------------------------------------------
INSERT INTO identity."Users" ("Id", "FirstName", "LastName", "PhoneNumber", "Email",
                              "PasswordHash", "IsActive", "FailedLoginAttempts", "CreatedAt")
VALUES ('a1111111-1111-4111-8111-111111111111', 'کاربر', 'تست', '09121234567', 'customer@whyland.local',
        crypt('Test@12345', gen_salt('bf', 10)), TRUE, 0, now() - interval '60 days')
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO identity."UserProfiles" ("Id", "UserId", "BirthDate", "Gender", "AvatarIsUserChoice", "CreatedAt")
VALUES ('c3333333-3333-4333-8333-333333333333', 'a1111111-1111-4111-8111-111111111111',
        DATE '1995-04-12', 1, FALSE, now())
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO identity."UserRoles" ("UserId", "RoleId", "CreatedAt")
SELECT 'a1111111-1111-4111-8111-111111111111'::uuid, r."Id", now()
FROM identity."Roles" r
WHERE r."Name" = 'User' AND r."IsDeleted" = FALSE
ON CONFLICT ("UserId", "RoleId") DO NOTHING;

-- ----------------------------------------------------------------------------
-- Categories
-- ----------------------------------------------------------------------------
INSERT INTO catalog."Categories" ("Name", "LatinName", "DisplayOrder", "IsActive", "IsDeleted", "CreatedAt")
SELECT v.name, v.latin, v.ord, TRUE, FALSE, now()
FROM (VALUES
        ('برنامه‌نویسی وب', 'WebDevelopment', 1),
        ('طراحی رابط کاربری', 'UiDesign', 2),
        ('داده و پایگاه داده', 'Data', 3),
        ('موبایل', 'Mobile', 4),
        ('امنیت', 'Security', 5),
        ('مهارت‌های نرم', 'SoftSkills', 6)
     ) AS v(name, latin, ord)
WHERE NOT EXISTS (
    SELECT 1 FROM catalog."Categories" c WHERE c."LatinName" = v.latin AND c."IsDeleted" = FALSE
);

-- ----------------------------------------------------------------------------
-- Courses (sixteen published rows: free, discounted and full price)
-- ----------------------------------------------------------------------------
INSERT INTO catalog."Courses" ("Name", "LatinName", "ShortDescription", "Slug", "Price",
                               "DiscountType", "DiscountValue", "IsSaleActive", "DisplayStatus",
                               "IsFeatured", "IsAmazing", "IsDeleted", "CreatedAt")
SELECT v.name, v.latin, v.short, v.slug, v.price,
       v.dtype, v.dvalue, v.sale, 1, v.featured, v.amazing, FALSE, v.created
FROM (VALUES
    ('آموزش کامل ASP.NET Core', 'AspNetCore', 'ساخت وب‌اپلیکیشن حرفه‌ای با ASP.NET Core', 'seed-course-01', 2500000::numeric, 1, 20::numeric, TRUE, TRUE, TRUE, now() - interval '90 days'),
    ('Entity Framework Core از صفر', 'EfCore', 'مدل‌سازی داده و مایگریشن با EF Core', 'seed-course-02', 1800000::numeric, 2, 300000::numeric, TRUE, TRUE, FALSE, now() - interval '85 days'),
    ('طراحی رابط کاربری با Figma', 'Figma', 'از وایرفریم تا پروتوتایپ قابل کلیک', 'seed-course-03', 1500000::numeric, 0, NULL::numeric, FALSE, FALSE, TRUE, now() - interval '80 days'),
    ('پایگاه داده PostgreSQL', 'Postgres', 'طراحی، کوئری و بهینه‌سازی', 'seed-course-04', 2000000::numeric, 1, 15::numeric, TRUE, FALSE, FALSE, now() - interval '75 days'),
    ('جاوااسکریپت مدرن', 'ModernJs', 'ES2023 و الگوهای کاربردی', 'seed-course-05', NULL::numeric, 0, NULL::numeric, FALSE, TRUE, FALSE, now() - interval '70 days'),
    ('Redis و کش کردن', 'Redis', 'کش، صف و ساختارهای داده در Redis', 'seed-course-06', 900000::numeric, 2, 150000::numeric, TRUE, FALSE, TRUE, now() - interval '65 days'),
    ('امنیت اپلیکیشن‌های وب', 'WebSecurity', 'OWASP و دفاع لایه‌به‌لایه', 'seed-course-07', 2200000::numeric, 0, NULL::numeric, FALSE, TRUE, FALSE, now() - interval '60 days'),
    ('Docker برای توسعه‌دهندگان', 'Docker', 'از image تا compose در عمل', 'seed-course-08', 1200000::numeric, 1, 10::numeric, TRUE, FALSE, FALSE, now() - interval '55 days'),
    ('معماری نرم‌افزار', 'Architecture', 'مرزها، وابستگی‌ها و تصمیم‌های معماری', 'seed-course-09', 3000000::numeric, 0, NULL::numeric, FALSE, TRUE, TRUE, now() - interval '50 days'),
    ('تست‌نویسی حرفه‌ای', 'Testing', 'تست واحد، یکپارچه و end-to-end', 'seed-course-10', 1400000::numeric, 2, 200000::numeric, TRUE, FALSE, FALSE, now() - interval '45 days'),
    ('CSS و Tailwind', 'Tailwind', 'طراحی سریع و واکنش‌گرا', 'seed-course-11', 800000::numeric, 0, NULL::numeric, FALSE, FALSE, FALSE, now() - interval '40 days'),
    ('Git و کار تیمی', 'Git', 'شاخه‌ها، بازبینی و انتشار', 'seed-course-12', NULL::numeric, 0, NULL::numeric, FALSE, FALSE, FALSE, now() - interval '35 days'),
    ('اپلیکیشن موبایل با .NET MAUI', 'Maui', 'یک کد، چند پلتفرم', 'seed-course-13', 1900000::numeric, 1, 25::numeric, TRUE, TRUE, FALSE, now() - interval '30 days'),
    ('تحلیل داده با Python', 'PythonData', 'pandas و مصورسازی', 'seed-course-14', 1600000::numeric, 0, NULL::numeric, FALSE, FALSE, FALSE, now() - interval '25 days'),
    ('مهارت ارائه و ارتباط', 'Communication', 'ارائهٔ فنی مؤثر برای تیم‌ها', 'seed-course-15', 600000::numeric, 2, 100000::numeric, TRUE, FALSE, FALSE, now() - interval '20 days'),
    ('CI/CD با GitHub Actions', 'CiCd', 'خط لولهٔ ساخت و انتشار خودکار', 'seed-course-16', 1100000::numeric, 0, NULL::numeric, FALSE, TRUE, FALSE, now() - interval '15 days')
) AS v(name, latin, short, slug, price, dtype, dvalue, sale, featured, amazing, created)
WHERE NOT EXISTS (
    SELECT 1 FROM catalog."Courses" c WHERE c."Slug" = v.slug AND c."IsDeleted" = FALSE
);

-- "IsSaleActive" is the purchasing switch (s7.2.6), not "this course has a discount": every seeded
-- course is meant to be buyable, while several of them carry no discount at all.
UPDATE catalog."Courses"
SET "IsSaleActive" = TRUE
WHERE "Slug" LIKE 'seed-course-%' AND "IsSaleActive" = FALSE;

-- Categories, instructors and images of the seeded courses
INSERT INTO catalog."CourseCategories" ("CourseId", "CategoryId")
SELECT c."Id", cat."Id"
FROM catalog."Courses" c
JOIN (VALUES
        ('seed-course-01', 'WebDevelopment'), ('seed-course-02', 'Data'),
        ('seed-course-03', 'UiDesign'),       ('seed-course-04', 'Data'),
        ('seed-course-05', 'WebDevelopment'), ('seed-course-06', 'Data'),
        ('seed-course-07', 'Security'),       ('seed-course-08', 'WebDevelopment'),
        ('seed-course-09', 'WebDevelopment'), ('seed-course-10', 'WebDevelopment'),
        ('seed-course-11', 'UiDesign'),       ('seed-course-12', 'SoftSkills'),
        ('seed-course-13', 'Mobile'),         ('seed-course-14', 'Data'),
        ('seed-course-15', 'SoftSkills'),     ('seed-course-16', 'WebDevelopment')
     ) AS m(slug, latin) ON m.slug = c."Slug"
JOIN catalog."Categories" cat ON cat."LatinName" = m.latin AND cat."IsDeleted" = FALSE
WHERE NOT EXISTS (
    SELECT 1 FROM catalog."CourseCategories" cc
    WHERE cc."CourseId" = c."Id" AND cc."CategoryId" = cat."Id"
);

INSERT INTO catalog."CourseInstructors" ("CourseId", "InstructorProfileId")
SELECT c."Id",
       CASE WHEN (c."Id" % 2) = 0
            THEN 'f1111111-1111-4111-8111-111111111111'::uuid
            ELSE 'f2222222-2222-4222-8222-222222222222'::uuid END
FROM catalog."Courses" c
WHERE c."Slug" LIKE 'seed-course-%' AND c."IsDeleted" = FALSE
ON CONFLICT ("CourseId", "InstructorProfileId") DO NOTHING;

UPDATE catalog."Courses"
SET "MainImage" = 'seed/course-' || right("Slug", 2) || '.jpg'
WHERE "Slug" LIKE 'seed-course-%' AND "MainImage" IS NULL;

-- ----------------------------------------------------------------------------
-- Sections and episodes
-- ----------------------------------------------------------------------------
INSERT INTO catalog."CourseSections" ("CourseId", "Title", "DisplayOrder", "IsDeleted", "CreatedAt")
SELECT c."Id", s.title, s.ord, FALSE, c."CreatedAt"
FROM catalog."Courses" c
CROSS JOIN (VALUES (1, 'معرفی و پیش‌نیازها'), (2, 'مفاهیم اصلی'), (3, 'پروژهٔ عملی')) AS s(ord, title)
WHERE c."Slug" LIKE 'seed-course-%' AND c."IsDeleted" = FALSE
  AND NOT EXISTS (
      SELECT 1 FROM catalog."CourseSections" x
      WHERE x."CourseId" = c."Id" AND x."Title" = s.title AND x."IsDeleted" = FALSE
  );

INSERT INTO catalog."Episodes" ("SectionId", "Title", "Description", "Duration",
                                "IsFree", "DisplayOrder", "IsDeleted", "CreatedAt")
SELECT s."Id", 'قسمت ' || g.n, 'محتوای آزمایشی قسمت ' || g.n, interval '12 minutes',
       (s."DisplayOrder" = 1 AND g.n = 1), g.n, FALSE, s."CreatedAt"
FROM catalog."CourseSections" s
JOIN catalog."Courses" c ON c."Id" = s."CourseId" AND c."Slug" LIKE 'seed-course-%'
CROSS JOIN generate_series(1, 4) AS g(n)
WHERE s."IsDeleted" = FALSE
  AND NOT EXISTS (
      SELECT 1 FROM catalog."Episodes" e
      WHERE e."SectionId" = s."Id" AND e."DisplayOrder" = g.n AND e."IsDeleted" = FALSE
  );

-- ----------------------------------------------------------------------------
-- Favorites (nine rows, so the wishlist has more than one page at six per page)
-- ----------------------------------------------------------------------------
INSERT INTO interactions."FavoriteCourses" ("UserId", "CourseId", "CreatedAt")
SELECT 'a1111111-1111-4111-8111-111111111111'::uuid, c."Id",
       now() - (row_number() OVER (ORDER BY c."Slug")) * interval '1 hour'
FROM catalog."Courses" c
WHERE c."Slug" IN ('seed-course-01', 'seed-course-02', 'seed-course-03', 'seed-course-04',
                   'seed-course-05', 'seed-course-06', 'seed-course-07', 'seed-course-08',
                   'seed-course-09')
  AND c."IsDeleted" = FALSE
  AND NOT EXISTS (
      SELECT 1 FROM interactions."FavoriteCourses" f
      WHERE f."UserId" = 'a1111111-1111-4111-8111-111111111111' AND f."CourseId" = c."Id"
  );

-- ----------------------------------------------------------------------------
-- Orders: two paid (seven owned courses) and one still pending
-- ----------------------------------------------------------------------------
INSERT INTO commerce."Orders" ("Id", "UserId", "TotalAmount", "Status", "PaidAt", "ExpiresAt",
                               "CouponDiscountAmount", "IsDeleted", "CreatedAt")
VALUES
    ('d1111111-1111-4111-8111-111111111111', 'a1111111-1111-4111-8111-111111111111',
     (SELECT COALESCE(SUM(CASE
                WHEN c."Price" IS NULL THEN 0
                WHEN c."IsSaleActive" = FALSE OR c."DiscountValue" IS NULL THEN c."Price"
                WHEN c."DiscountType" = 1 THEN c."Price" - (c."Price" * c."DiscountValue" / 100)
                WHEN c."DiscountType" = 2 THEN GREATEST(c."Price" - c."DiscountValue", 0)
                ELSE c."Price" END), 0)
      FROM catalog."Courses" c
      WHERE c."Slug" IN ('seed-course-01', 'seed-course-02', 'seed-course-03', 'seed-course-04')),
     1, now() - interval '10 days', NULL, 0, FALSE, now() - interval '10 days'),

    ('d2222222-2222-4222-8222-222222222222', 'a1111111-1111-4111-8111-111111111111',
     (SELECT COALESCE(SUM(CASE
                WHEN c."Price" IS NULL THEN 0
                WHEN c."IsSaleActive" = FALSE OR c."DiscountValue" IS NULL THEN c."Price"
                WHEN c."DiscountType" = 1 THEN c."Price" - (c."Price" * c."DiscountValue" / 100)
                WHEN c."DiscountType" = 2 THEN GREATEST(c."Price" - c."DiscountValue", 0)
                ELSE c."Price" END), 0)
      FROM catalog."Courses" c
      WHERE c."Slug" IN ('seed-course-05', 'seed-course-06', 'seed-course-07')),
     1, now() - interval '4 days', NULL, 0, FALSE, now() - interval '4 days'),

    ('d3333333-3333-4333-8333-333333333333', 'a1111111-1111-4111-8111-111111111111',
     (SELECT COALESCE(c."Price", 0) FROM catalog."Courses" c WHERE c."Slug" = 'seed-course-09'),
     0, NULL, now() + interval '1 day', 0, FALSE, now() - interval '30 minutes')
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO commerce."OrderItems" ("OrderId", "CourseId", "Quantity", "UnitPrice", "TotalPrice", "CreatedAt")
SELECT o."Id", c."Id", 1,
       CASE
           WHEN c."Price" IS NULL THEN 0
           WHEN c."IsSaleActive" = FALSE OR c."DiscountValue" IS NULL THEN c."Price"
           WHEN c."DiscountType" = 1 THEN c."Price" - (c."Price" * c."DiscountValue" / 100)
           WHEN c."DiscountType" = 2 THEN GREATEST(c."Price" - c."DiscountValue", 0)
           ELSE c."Price" END,
       CASE
           WHEN c."Price" IS NULL THEN 0
           WHEN c."IsSaleActive" = FALSE OR c."DiscountValue" IS NULL THEN c."Price"
           WHEN c."DiscountType" = 1 THEN c."Price" - (c."Price" * c."DiscountValue" / 100)
           WHEN c."DiscountType" = 2 THEN GREATEST(c."Price" - c."DiscountValue", 0)
           ELSE c."Price" END,
       o."CreatedAt"
FROM commerce."Orders" o
JOIN (VALUES
        ('d1111111-1111-4111-8111-111111111111', 'seed-course-01'),
        ('d1111111-1111-4111-8111-111111111111', 'seed-course-02'),
        ('d1111111-1111-4111-8111-111111111111', 'seed-course-03'),
        ('d1111111-1111-4111-8111-111111111111', 'seed-course-04'),
        ('d2222222-2222-4222-8222-222222222222', 'seed-course-05'),
        ('d2222222-2222-4222-8222-222222222222', 'seed-course-06'),
        ('d2222222-2222-4222-8222-222222222222', 'seed-course-07'),
        ('d3333333-3333-4333-8333-333333333333', 'seed-course-09')
     ) AS m(order_id, slug) ON m.order_id::uuid = o."Id"
JOIN catalog."Courses" c ON c."Slug" = m.slug
WHERE NOT EXISTS (
    SELECT 1 FROM commerce."OrderItems" i WHERE i."OrderId" = o."Id" AND i."CourseId" = c."Id"
);

-- ----------------------------------------------------------------------------
-- Payments and invoices for the two paid orders
-- ----------------------------------------------------------------------------
INSERT INTO commerce."Payments" ("Id", "OrderId", "PaymentMethod", "Amount", "Status",
                                 "TrackingNumber", "PaidAt", "CreatedAt")
SELECT p.payment_id::uuid, o."Id", 1, o."TotalAmount", 1,
       'SEED-' || right(o."Id"::text, 8), o."PaidAt", o."CreatedAt"
FROM commerce."Orders" o
JOIN (VALUES
        ('d1111111-1111-4111-8111-111111111111', 'e1111111-1111-4111-8111-111111111111'),
        ('d2222222-2222-4222-8222-222222222222', 'e2222222-2222-4222-8222-222222222222')
     ) AS p(order_id, payment_id) ON p.order_id::uuid = o."Id"
WHERE o."Status" = 1
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO commerce."Invoices" ("Id", "InvoiceNumber", "InvoiceDate", "OrderId", "PaymentId", "UserId",
                                 "CustomerName", "CustomerPhone", "CustomerEmail",
                                 "Subtotal", "Discount", "CouponCode", "CouponDiscount", "Tax",
                                 "FinalAmount", "PaymentStatus", "IsDeleted", "CreatedAt")
SELECT p."Id", 'INV-SEED-' || right(o."Id"::text, 4), o."PaidAt", o."Id", p."Id", o."UserId",
       'کاربر تست', '09121234567', 'customer@whyland.local',
       o."TotalAmount", 0, NULL, 0, 0, o."TotalAmount", 1, FALSE, o."PaidAt"
FROM commerce."Orders" o
JOIN commerce."Payments" p ON p."OrderId" = o."Id"
WHERE o."Id" IN ('d1111111-1111-4111-8111-111111111111', 'd2222222-2222-4222-8222-222222222222')
  AND NOT EXISTS (SELECT 1 FROM commerce."Invoices" i WHERE i."OrderId" = o."Id" AND i."IsDeleted" = FALSE)
ON CONFLICT ("Id") DO NOTHING;

-- The lines are written from the order items of every seeded invoice that has none yet.
INSERT INTO commerce."InvoiceItems" ("Id", "InvoiceId", "CourseId", "ProductName", "Quantity",
                                     "UnitPrice", "Discount", "TotalPrice", "CreatedAt")
SELECT gen_random_uuid(), i."Id", oi."CourseId", c."Name", oi."Quantity",
       oi."UnitPrice", 0, oi."TotalPrice", i."CreatedAt"
FROM commerce."Invoices" i
JOIN commerce."OrderItems" oi ON oi."OrderId" = i."OrderId"
JOIN catalog."Courses" c ON c."Id" = oi."CourseId"
WHERE i."InvoiceNumber" LIKE 'INV-SEED-%'
  AND NOT EXISTS (SELECT 1 FROM commerce."InvoiceItems" x WHERE x."InvoiceId" = i."Id");

-- ----------------------------------------------------------------------------
-- Course ownership and a little learning progress
-- ----------------------------------------------------------------------------
INSERT INTO learning."UserCourses" ("UserId", "CourseId", "OrderId", "PurchasedAt")
SELECT o."UserId", oi."CourseId", oi."OrderId", o."PaidAt"
FROM commerce."Orders" o
JOIN commerce."OrderItems" oi ON oi."OrderId" = o."Id"
WHERE o."Id" IN ('d1111111-1111-4111-8111-111111111111', 'd2222222-2222-4222-8222-222222222222')
  AND NOT EXISTS (
      SELECT 1 FROM learning."UserCourses" uc
      WHERE uc."UserId" = o."UserId" AND uc."CourseId" = oi."CourseId"
  );

INSERT INTO learning."UserEpisodeProgresses" ("UserId", "EpisodeId", "Status",
                                              "FirstWatchedAt", "CompletedAt", "LastWatchedAt",
                                              "CreatedAt", "UpdatedAt")
SELECT 'a1111111-1111-4111-8111-111111111111'::uuid, e."Id", 2,
       now() - interval '3 days', now() - interval '3 days', now() - interval '3 days',
       now() - interval '3 days', now() - interval '3 days'
FROM catalog."Episodes" e
JOIN catalog."CourseSections" s ON s."Id" = e."SectionId"
JOIN catalog."Courses" c ON c."Id" = s."CourseId"
WHERE c."Slug" IN ('seed-course-01', 'seed-course-02')
  AND s."DisplayOrder" = 1
  AND e."IsDeleted" = FALSE
  AND NOT EXISTS (
      SELECT 1 FROM learning."UserEpisodeProgresses" p
      WHERE p."UserId" = 'a1111111-1111-4111-8111-111111111111' AND p."EpisodeId" = e."Id"
  );

-- ----------------------------------------------------------------------------
-- Curriculum media: one free preview and one locked episode per seeded course
-- ----------------------------------------------------------------------------
-- The two files below already exist under the protected media root, so the course page's player
-- has something real to stream through /media/episodes/{id}/video. The first episode stays the free
-- preview every course already had; the second one is the paid one the page must refuse.
UPDATE catalog."Episodes" e
SET "Video" = 'videos/46711028c6a445fe889e0a55118dd5b2.mp4'
FROM catalog."CourseSections" s
JOIN catalog."Courses" c ON c."Id" = s."CourseId"
WHERE e."SectionId" = s."Id"
  AND c."Slug" LIKE 'seed-course-%'
  AND s."DisplayOrder" = 1 AND e."DisplayOrder" = 1
  AND e."IsDeleted" = FALSE AND e."Video" IS NULL;

UPDATE catalog."Episodes" e
SET "Video" = 'videos/facf5a2645944165af43d1400154a907.mp4'
FROM catalog."CourseSections" s
JOIN catalog."Courses" c ON c."Id" = s."CourseId"
WHERE e."SectionId" = s."Id"
  AND c."Slug" LIKE 'seed-course-%'
  AND s."DisplayOrder" = 1 AND e."DisplayOrder" = 2
  AND e."IsDeleted" = FALSE AND e."Video" IS NULL;

-- ----------------------------------------------------------------------------
-- Episode descriptions, so the curriculum shows what each lesson covers
-- ----------------------------------------------------------------------------
UPDATE catalog."Episodes"
SET "Description" = 'در این قسمت ' || "Title" ||
    ' را گام‌به‌گام بررسی می‌کنیم: ابتدا مفهوم را معرفی می‌کنیم، سپس یک نمونهٔ واقعی را با هم می‌سازیم و در پایان تمرین کوتاهی برای تثبیت مطالب داریم.'
WHERE "IsDeleted" = FALSE AND "Description" IS NULL;

-- ----------------------------------------------------------------------------
-- Rich descriptions and FAQs for the seeded courses
-- ----------------------------------------------------------------------------
UPDATE catalog."Courses"
SET "Description" =
    '<p>این دوره از مبانی شروع می‌شود و تا ساخت یک پروژهٔ کامل ادامه دارد. هر فصل با مثال عملی همراه است.</p>' ||
    '<h2>چه چیزی یاد می‌گیرید</h2>' ||
    '<ul><li>مفاهیم پایه و اصطلاحات کلیدی</li><li>الگوهای کاربردی در پروژه‌های واقعی</li>' ||
    '<li>اشتباه‌های رایج و راه درست انجام کار</li></ul>' ||
    '<h3>پیش‌نیازها</h3>' ||
    '<p>آشنایی مقدماتی با کامپیوتر کافی است؛ بقیهٔ مطالب در دوره آموزش داده می‌شود.</p>'
WHERE "Slug" LIKE 'seed-course-%' AND "IsDeleted" = FALSE AND "Description" IS NULL;

INSERT INTO catalog."CourseFaqs" ("CourseId", "Title", "Description", "DisplayOrder",
                                    "IsActive", "IsDeleted", "CreatedAt")
SELECT c."Id", q.title, q.body, q.ord, TRUE, FALSE, c."CreatedAt"
FROM catalog."Courses" c
CROSS JOIN (VALUES
    (1, 'آیا این دوره برای مبتدیان مناسب است؟',
        'بله، دوره از سطح مقدماتی شروع می‌شود و مفاهیم گام‌به‌گام با مثال عملی توضیح داده می‌شوند.'),
    (2, 'بعد از خرید، دسترسی چه مدت است؟',
        'دسترسی به تمام قسمت‌ها و به‌روزرسانی‌های بعدی دوره دائمی است و محدودیت زمانی ندارد.'),
    (3, 'آیا امکان پخش ویدیوها بدون خرید وجود دارد؟',
        'قسمت‌های رایگان برای همه قابل پخش است؛ بقیهٔ قسمت‌ها فقط پس از خرید یا برای مدرس دوره باز می‌شوند.')
) AS q(ord, title, body)
WHERE c."Slug" LIKE 'seed-course-%' AND c."IsDeleted" = FALSE
  AND NOT EXISTS (
      SELECT 1 FROM catalog."CourseFaqs" f
      WHERE f."CourseId" = c."Id" AND f."Title" = q.title AND f."IsDeleted" = FALSE
  );

-- ----------------------------------------------------------------------------
-- Coupons for the upcoming coupon flow
-- ----------------------------------------------------------------------------
INSERT INTO commerce."Coupons" ("Id", "Code", "Type", "Value", "MinOrderAmount", "UsageLimit",
                                "UsedCount", "StartDate", "EndDate", "IsActive", "IsDeleted", "CreatedAt")
VALUES
    ('aa111111-1111-4111-8111-111111111111', 'WELCOME10', 0, 10, 500000, 100, 0,
     now() - interval '30 days', now() + interval '90 days', TRUE, FALSE, now()),
    ('aa222222-2222-4222-8222-222222222222', 'OFF200000', 1, 200000, 1000000, NULL, 0,
     now() - interval '30 days', now() + interval '90 days', TRUE, FALSE, now())
ON CONFLICT ("Id") DO NOTHING;

COMMIT;

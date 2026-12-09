# Whyland — Operation Flows

> The request paths the code actually implements, from a browser click to the database and back. Route names come from controllers and Razor Pages; authorization is noted where it applies.

<!-- toc:start -->
## Contents

- [1. Public site map](#sec-1)
  - [1.1 Catalogue filtering](#sec-2)
  - [1.2 Course page access decision](#sec-3)
- [2. Sign-in and account flows](#sec-4)
- [3. Cart](#sec-5)
- [4. Checkout and payment](#sec-6)
  - [4.1 Step 1 — information](#sec-7)
  - [4.2 Step 2 — payment](#sec-8)
  - [4.3 Step 3 — callback and settlement](#sec-9)
  - [4.4 Simulated gateway](#sec-10)
  - [4.5 Expiration worker](#sec-11)
  - [4.6 Payment outcome summary](#sec-12)
- [5. Student area](#sec-13)
  - [5.1 Playback and progress](#sec-14)
- [6. Comments and favorites](#sec-15)
- [7. Media pipeline](#sec-16)
- [8. Admin panel](#sec-17)
  - [8.1 Standard CRUD sequence](#sec-18)
  - [8.2 Ordering](#sec-19)
  - [8.3 Course lifecycle](#sec-20)
  - [8.4 Invoice immutability](#sec-21)
- [9. Settings and public rendering](#sec-22)
- [10. Search](#sec-23)
- [11. Error handling](#sec-24)
- [12. Support tickets](#sec-45)

---

<!-- toc:end -->

<a id="sec-1"></a>

## 1. Public site map

| Route | Controller / page | Auth | What it does |
|---|---|---|---|
| `GET /` | `HomeController.Index` | anonymous | Home page from `SiteSettings` + featured/amazing courses + latest posts |
| `GET /courses` | `CoursesController.Index` | anonymous | Published catalogue with search, category, instructor, price, sort, generic filter picker, paging |
| `GET /courses/{slug}` | `CoursesController.Details` | anonymous (buyer/staff detected) | Course page, curriculum, player selection, comments, wishlist button |
| `POST /courses/{id}/progress` | `CoursesController.Progress` | signed in | Stores playback position (max 86400 s) |
| `POST /courses/{id}/wishlist` | `CoursesController.Wishlist` | signed in | Add/remove favorite, then back to the course |
| `POST /courses/{id}/comments` | `CoursesController.AddComment` | signed in | Comment or reply on a course |
| `POST /courses/{id}/comments/{commentId}/delete` | `CoursesController.DeleteComment` | signed in (owner) | Soft-deletes own comment |
| `GET /blog`, `GET /blog/{slug}` | `BlogController` | anonymous | Published posts, sidebar, search, sort, paging; article + comments |
| `POST /blog/{id}/comments`, `.../{commentId}/delete` | `BlogController` | signed in | Blog comments and own-comment removal |
| `GET /faq` | `FaqController.Index` | anonymous | Active site FAQs in display order |
| `GET /contact` | `ContactController.Index` | anonymous | Static contact page |
| `GET /search/autocomplete?q=&scope=all\|courses\|blogs` | `SearchController` | anonymous | JSON suggestions: 5 per section combined, 6 for one scope |
| `GET /media/episodes/{id}/video` | `MediaController.EpisodeVideo` | ownership / free preview / staff | Streams protected MP4 or redirects to an authorized external URL |
| `GET /media/attachments/{id}` | `MediaController.Attachment` | ownership / staff | Streams a protected attachment |
| `GET /health`, `/health/live`, `/health/ready`, `/metrics` | operational endpoints | anonymous | Probes and metrics |

<a id="sec-2"></a>

### 1.1 Catalogue filtering

`PublicCourseCatalogOptions` whitelists filterable properties and normalizes `sort` (`newest`, `oldest`, `cheapest`, `expensive`, `popular`) and `price` (`all`, `free`, `paid`). The picker adds at most 10 conditions; an unknown property, invalid operator, blank value or full list leaves the current URL unchanged. Out-of-range pages settle on a real page.

<a id="sec-3"></a>

### 1.2 Course page access decision

`GetCoursePageQuery` receives `(slug, viewerId, isStaff, episodeId)` and returns the course plus `Viewer` flags and `ActiveEpisodeId`. Only published courses are reachable (staff may preview). The view never receives a storage key — only an episode id the player requests from `/media/...`.

<a id="sec-4"></a>

## 2. Sign-in and account flows

```
OTP:        /Account/SendCode → /Account/VerifyCode → [/Account/CompleteRegistration]
Password:   /Account/LoginWithPassword
Google:     /Account/ExternalChallenge → Google → /signin-google → /Account/ExternalCallback
Recovery:   /Password/Forgot → /Password/ForgotConfirm
First pwd:  /Password/SetPassword  (+ SendPhoneCode / VerifyPhoneCode)
Change:     /Password/Change
Logout:     POST /Account/Logout
```

Details of each path, lockout rules and the Google claim mapping are in [Whyland-Auth-Setup.md](Whyland-Auth-Setup.md).

<a id="sec-5"></a>

## 3. Cart

All actions require a signed-in user; the user id always comes from the cookie.

| Action | Behaviour |
|---|---|
| `GET /Cart` | Prices the stored Redis cart and renders it (or the empty state) |
| `POST /Cart/Add?courseId=&quantity=` | Adds one seat; quantity is normalized to 1 (a course is a one-seat entitlement). Fails if the course is not purchasable or already owned |
| `POST /Cart/Remove?courseId=` | Removes the line |
| `POST /Cart/ApplyCoupon?code=` | Stores only the code; the amount is recomputed server-side. Rate-limited (`coupon`, 20/min) |
| `POST /Cart/RemoveCoupon` | Removes the code and restores the undiscounted total |
| `POST /Cart/Clear` | Empties the cart |

`CartPricing` is the single pricing path used by the cart page and checkout:

1. Read the Redis cart (`ICartStore`).
2. Resolve current course rows and drop lines that are no longer purchasable or are already owned (the stored cart is pruned too).
3. Compute each line's effective price from the course price/discount.
4. Re-evaluate the stored coupon against the *current* subtotal, date and usage; an ineligible coupon is removed and reported (`CouponRemoved`).
5. Return lines, subtotal, coupon discount and total.

Prices are never accepted from the browser.

<a id="sec-6"></a>

## 4. Checkout and payment

<a id="sec-7"></a>

### 4.1 Step 1 — information

`GET /Checkout` → `GetCheckoutSummaryQuery` → renders customer fields, coupon card, priced summary. An empty cart or a pricing failure redirects back to `/Cart` with a message.

`POST /Checkout/ApplyCoupon` and `/Checkout/RemoveCoupon` behave exactly like the cart actions.

<a id="sec-8"></a>

### 4.2 Step 2 — payment

`GET /Checkout/Payment` offers the methods allowed by configuration:

| `Payment:Provider` | Methods offered | Settlement |
|---|---|---|
| `ZarinPal` | Bank gateway, **ZarinPal** (preselected), SnappPay | ZarinPal → real/sandbox provider; the other two → in-process simulator |
| anything else (`Simulated`) | Bank gateway only | in-process simulator |

`POST /Checkout/Pay?paymentMethod=` → `CreateOrderCommand`:

1. Price the cart again (never trust the rendered total).
2. Require a non-empty cart, positive total, existing customer and a phone number (otherwise `Checkout.PhoneRequired`).
3. Build `Order.Create(...)` with frozen line prices, `ExpiresAt = now + Payment:PendingOrderExpirationMinutes` (default 30).
4. Create a `Payment` for the order total with the selected method.
5. Conditionally reserve one coupon use (`TryReserveAsync`), which only lands while usage is still available.
6. Save order + payment.
7. Ask the gateway for an attempt (`RequestAsync`), attach the returned authority, save again.
8. Redirect the browser to the gateway URL.

An absolute `callbackUrl` is composed by the controller from the current request scheme/host — the application layer never guesses a public address.

<a id="sec-9"></a>

### 4.3 Step 3 — callback and settlement

`GET /Checkout/Callback?authority=&status=` (anonymous; the provider redirects here) →
`ProcessPaymentCallbackCommand`:

1. Find the payment by authority. Unknown → failure back to the cart.
2. Pick the gateway that matches the **stored** payment method, so a simulator attempt is never confirmed by ZarinPal and vice versa.
3. If already `Successful`: replay is idempotent; return the paid order (or log an error if the order is not Paid).
4. If not `Pending`: return the order's result without writing.
5. If `status != OK`: fail the attempt — atomically transition the order out of Pending, mark the payment failed, release the coupon, save.
6. If `status == OK`: **verify with the provider** (`VerifyAsync`). The query string is only a hint.
7. On a failed verification: same failure path as step 5.
8. On success: atomically mark the order Paid (`TryMarkPaidAsync`). If the pending window closed first, the payment is still recorded successful but **no access and no invoice** are granted, and an error is logged.
9. Mark the payment successful with the provider reference.
10. Grant `UserCourse` once per course (existing enrollments are left alone).
11. Issue the invoice if the order has none: customer snapshot, line names/prices, coupon code/discount, tax `0`, number `WL-yyyyMMdd-<first 12 hex of order id>`.
12. Save; clear the Redis cart; emit `PaymentSucceeded`.

`GET /Checkout/Result/{id}` shows the paid/failed state and links to the invoice; access is scoped to the signed-in owner.

<a id="sec-10"></a>

### 4.4 Simulated gateway

`GET /checkout/simulate/{authority}` accepts only authorities starting with `SIM`. The page offers “successful payment” and “failed/cancel”; both submit GET to `/Checkout/Callback` with `status=OK` or `NOK`. No money moves.

<a id="sec-11"></a>

### 4.5 Expiration worker

`PendingOrderExpirationService` ticks every `ExpirationSweepIntervalSeconds` (60 s) and calls `PendingOrderExpirationProcessor`:

- Load up to `ExpirationBatchSize` (100) expired pending orders, at most 10 batches per tick.
- Per order, in one transaction: `TryCancelIfExpiredAsync` (only if still Pending), cancel pending payments, release the coupon.
- A failure is logged and retried on the next sweep.

<a id="sec-12"></a>

### 4.6 Payment outcome summary

| Order | Payment | Access | Invoice | Cart |
|---|---|---|---|---|
| Paid | Successful | Granted once per course | Issued once | Cleared |
| Failed / Cancelled | Failed / Cancelled | None | None | Kept for retry |
| Expired before callback | Recorded successful (late) | None | None | Kept (order cancelled) |

<a id="sec-13"></a>

## 5. Student area

All routes require sign-in and derive the user from the cookie.

| Route | Content |
|---|---|
| `GET /Profile` | Dashboard: identity, contact data, membership date |
| `GET /Profile/Edit`, `POST /Profile/Edit` | Name/e-mail, Jalali birth date, gender, avatar upload/removal |
| `GET /Profile/Courses?page=` | Purchased courses with progress, 6 per page |
| `GET /Profile/Favorites?page=` | Wishlist, 6 per page; removal re-renders page 1 |
| `GET /Profile/Payments` | Payment history of the account's orders |
| `GET /Profile/Invoices` | Issued invoices |
| `GET /Profile/Invoice/{id}` | Invoice detail; another account's id answers 404 |
| `GET /Profile/InvoicePdf/{id}` | PDF from the stored snapshot; same ownership rule |
| `POST /Profile/RemoveFavorite` | Removes a favorite |

Avatar uploads go through the same validated image pipeline as admin images: signature/decode validation, size ceiling, server-generated name and old-file cleanup.

<a id="sec-14"></a>

### 5.1 Playback and progress

- The course player calls `/media/episodes/{id}/video`. Access is granted when the episode is a free preview, the caller owns the course (`UserCourse`), or the caller holds `course.view` (staff preview).
- An external video URL is validated as absolute http(s) and then redirected to; a stored video is streamed with range support.
- The player posts `/courses/{courseId}/progress` (form: `episodeId`, `positionSeconds`) with antiforgery; the value is clamped to 0…86400.
- `UserEpisodeProgress` stores the last position and a status. Completion is decided by `Learning:EpisodeCompletionThreshold` (default 0.9 of the duration).

<a id="sec-15"></a>

## 6. Comments and favorites

- Comments target exactly one of course or blog post, optionally as a reply to another comment on the same target.
- Authors come from the cookie; the handler re-checks ownership on delete, so a crafted id cannot delete another person's comment.
- Admin moderation is read/delete only (`comment.view`, `comment.delete`) and is scoped to a course or a blog post.
- Favorites are unique per (user, course); adding twice or removing a missing link is treated as the desired end state by the controller.

<a id="sec-16"></a>

## 7. Media pipeline

| Step | Rule |
|---|---|
| Upload | Images: signature/decode validation, allowlisted type, size ceiling (`FileStorage:MaxFileSizeBytes`, 10 MB), server-generated name, old file removed on replace |
| Video | MP4 only, duration read from the file (max 24 h), size ceiling 500 MB, stored under `wwwroot/uploads/media/videos` (never statically served) |
| Attachments | Extension allowlist (pdf, zip, rar, 7z, office, txt, mp3), 100 MB each, max 10 per episode |
| Serving | `/media/...` only, after authorization; `Cache-Control: private, no-store`, `nosniff`, `CORP: same-origin`; range requests enabled |
| Direct access | The pipeline returns 404 for any path under `/uploads/media` |
| Deletion | Removing a video/attachment deletes the file through the storage adapter; soft-deleted rows keep the file only where restore is supported |

<a id="sec-17"></a>

## 8. Admin panel

Base URL: `/Admin`. Every page requires `dashboard.view` through the area convention.

| Section | Route | Key permissions |
|---|---|---|
| Dashboard | `/Admin/Home/Index` | dashboard.view |
| Global search | `GET /Admin/Home/Index?handler=GlobalSearch&q=&categories=` | dashboard.view + the view key of each searched module |
| Sales report | `/Admin/Commerce/SalesReport` | dashboard.view |
| System health | `/Admin/SystemHealth` | dashboard.view |
| Courses | `/Admin/Catalog/Courses` (+ `?handler=Rows/Fields/FormOptions/Details/Create/Update/UploadImage/Delete`), `/Admin/Catalog/Courses/Trash` | course.view for the page; create/edit/delete per handler |
| Categories | `/Admin/Catalog/Categories` (+ Trash) | category.* |
| Sections | `/Admin/Catalog/Courses/CourseSections?courseId=` | course.view/edit |
| Episodes | `/Admin/Catalog/Courses/Episodes?courseId=&sectionId=` | course.view/edit |
| Episode attachments | `/Admin/Catalog/Courses/Episodes/EpisodeAttachments?...` | course.view/edit |
| Course FAQs | `/Admin/Catalog/Courses/CourseFaqs?courseId=` | course.view/edit |
| Course comments | `/Admin/Catalog/Courses/Comments` (+ `/Trash`) | comment.view/delete |
| Users | `/Admin/Users` | user.view + create/edit |
| Instructors | `/Admin/InstructorProfile`, `/Admin/InstructorProfile/Details` | user.view/edit |
| Roles | `/Admin/Authorization/Roles` (+ Trash) | role.view + manage |
| Orders / Payments / Invoices | `/Admin/Commerce/Orders`, `/Payments`, `/Invoices` | order.view / payment.view / invoice.view |
| Coupons | `/Admin/Commerce/Coupons` (+ Trash) | coupon.* |
| Blog posts / categories | `/Admin/Blog/BlogPosts` (+ Trash), `/Admin/Blog/BlogPosts/Comments` (+ Trash), `/Admin/Blog/BlogCategories` (+ Trash) | blog.* / blogcategory.* |
| Site FAQs | `/Admin/Content/Faqs` (+ Trash) | faq.* |
| Site settings | `/Admin/SiteSettings/General`, `/Home`, `/Seo`, `/Contact` | setting.view/edit |
| Support tickets | `/Admin/Support/Tickets` (+ Trash), `/Admin/Support/Tickets/Details?id=` | ticket.view; reply/priority/transfer/close with ticket.reply; delete with ticket.delete |
| Departments and topics | `/Admin/Support/Departments` (+ Trash), `/Admin/Support/Departments/Topics?departmentId=` (+ Trash) | ticket.department.manage |
| Errors | `/Admin/Error`, `/Admin/StatusCode` | dashboard.view |

<a id="sec-18"></a>

### 8.1 Standard CRUD sequence

1. Page loads the scaffold; the table body is fetched separately by `?handler=Rows` with `DataTableFilter` + generic `filters` (server-side paging/sorting/search).
2. `?handler=Fields` returns the filterable fields and accepted operators; `?handler=FormOptions`/`Options` returns select data.
3. Create/edit modal posts to `?handler=Create|Update` (often multipart for images).
4. Delete posts to `?handler=Delete` → soft delete (`MarkDeleted`) → row leaves the normal list.
5. Trash page (`/Trash`) lists `IgnoreQueryFilters()` rows; restore clears the stamps; purge performs a hard delete where the module exposes it.
6. Every handler returns the flat `{isSuccess, message}` envelope (or `{isSuccess, data}` for reads); a denied key returns HTTP 403 with the same envelope.

<a id="sec-19"></a>

### 8.2 Ordering

Sections, episodes, FAQs, categories, blog categories/posts, attachments and support departments/topics have explicit `DisplayOrder`. Reorder handlers receive the row list, rewrite weights, and the audit interceptor deliberately does **not** stamp `UpdatedAt/By` for a DisplayOrder-only change.

<a id="sec-20"></a>

### 8.3 Course lifecycle

`Create/Update` validate slug shape, price > 0 (null = free), discount rules (percentage 0–100; fixed ≤ price; fixed requires a price), and display status. Relations are replaced as a set (`ReplaceCategories`, `ReplaceInstructors`). The cover image is its own intent: stored first, then attached to the row; replacement deletes the previous file.

<a id="sec-21"></a>

### 8.4 Invoice immutability

Invoices are read-only in the panel by design: no create/update/delete handler exists, only list/detail/PDF. The entity freezes customer, coupon and money snapshots at issue time.

<a id="sec-22"></a>

## 9. Settings and public rendering

`SiteSetting` rows are keyed strings grouped into `General`, `SEO`, `Contact`, `Home`. The seeder inserts the full default catalog; the admin pages edit a group at a time. `SiteContextService` caches the resolved snapshot for public layouts (title, logos, favicon, footer, contact details, hero and home-section copy, meta tags). Image-valued settings are stored through the same image pipeline.

<a id="sec-23"></a>

## 10. Search

- Global public autocomplete: published courses and blog posts only, limit 5 per section or 6 for a single scope; URLs and Jalali dates are hydrated in the controller.
- Admin header search: categories are intersected with the caller's permissions (`course.view`, `user.view`, `order.view`, `invoice.view`, `coupon.view`, `blog.view`) and each hit links to the target page with filter and `open` query parameters.

<a id="sec-24"></a>

## 11. Error handling

- Public 404/403/500 are re-executed as real pages; a 401 is rendered as 404 to avoid confirming an address.
- Admin errors re-execute into `/Admin/Error` or `/Admin/StatusCode`, keeping the original status.
- Validation failures come back as a readable message built from the aggregated `Error`; details stay in logs.
- Media failures map to 401/403/404/500 without leaking storage paths.

<a id="sec-45"></a>

## 12. Support tickets

### 12.1 Customer flow

| Step | Request | Behaviour |
|---|---|---|
| 1 | `GET /profile/tickets?status=&page=` | Only the signed-in customer's tickets, 10 per page, a status filter and the `Answered` count for the badge |
| 2 | `GET /profile/tickets/new` | Active departments that hold at least one active topic, with their topics |
| 3 | `POST /profile/tickets/new` | Department/topic must be active and the topic must belong to the department; `Ticket.Create` opens the ticket with the first message and status `Open`; then a SignalR notification and a redirect to the thread |
| 4 | `GET /profile/tickets/{id:guid}` | Ownership is checked; another customer's ticket returns 404. The thread, its attachments and the reopen-window hint render |
| 5 | `POST /profile/tickets/{id:guid}/reply` | Body is required; an `Answered` ticket moves to `CustomerReplied`; a closed ticket reopens automatically inside 7 days, after that the reopen-window error returns |
| 6 | `POST /profile/tickets/{id:guid}/close` | The ticket closes with `ClosedAt`/`ClosedBy` |

Each message accepts up to 3 attachments of up to 5 MB (jpeg/png/webp/pdf). The file goes through `IAttachmentStorageService` and is served only from `/media/support/{attachmentId}` after ownership or `ticket.view` is proven.

### 12.2 Staff flow

1. `/Admin/Support/Tickets` shows the queue with a server-side table, the generic filter picker, status shortcuts and the awaiting-staff badge (`ticket.view`).
2. The details page sends a staff reply (`ticket.reply`) and the ticket becomes `Answered`; priority can be overridden by hand.
3. A transfer is allowed only to an active department and an active topic of that department; it writes a system timeline message and keeps the status unchanged.
4. Closing sets `ClosedAt`/`ClosedBy`; a soft delete (`ticket.delete`) moves it to the trash with restore and purge, and a purge also removes the attachment files.
5. A department or topic that still holds an open ticket is not deleted; its configuration needs `ticket.department.manage`.

### 12.3 Live updates

Clients connect to the cookie-authenticated hub at `/hubs/support`. A customer joins with `JoinTicketThread` after ownership is verified; a staff client connects with `?role=staff` and `ticket.view`. Events: `TicketMessageReceived`, `TicketStateChanged`, `SupportInboxUpdated`, `CustomerTicketBadgeUpdated` and `SupportStaffBadgeUpdated`. Notifications are sent only after commit; a transport failure is logged only.

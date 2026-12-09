# Whyland — Software Requirements Specification (as built)

> This SRS describes the system that exists in this repository. It replaces earlier specifications: every requirement below is traceable to code, and anything not implemented is listed as out of scope rather than as a pending requirement.

<!-- toc:start -->
## Contents

- [1. Introduction](#sec-1)
  - [1.1 Purpose](#sec-2)
  - [1.2 Scope of the delivered system](#sec-3)
  - [1.3 Definitions](#sec-4)
  - [1.4 Actors](#sec-5)
- [2. Overall description](#sec-6)
  - [2.1 Product perspective](#sec-7)
  - [2.2 Operating environment](#sec-8)
  - [2.3 Design constraints](#sec-9)
- [3. Functional requirements](#sec-10)
  - [3.1 Public content](#sec-11)
  - [3.2 Accounts and authentication](#sec-12)
  - [3.3 Profile and learning](#sec-13)
  - [3.4 Cart, coupons and checkout](#sec-14)
  - [3.5 Engagement and support](#sec-15)
  - [3.6 Admin panel](#sec-16)
  - [3.7 SMS service](#sec-17)
- [4. Business rules](#sec-18)
- [5. Non-functional requirements](#sec-19)
  - [5.1 Security](#sec-20)
  - [5.2 Performance and capacity](#sec-21)
  - [5.3 Reliability and data integrity](#sec-22)
  - [5.4 Maintainability](#sec-23)
  - [5.5 Usability and localization](#sec-24)
  - [5.6 Observability and operations](#sec-25)
- [6. Data requirements](#sec-26)
- [7. Interfaces](#sec-27)
- [8. Out of scope (current version)](#sec-28)
- [9. Acceptance summary](#sec-29)

---

<!-- toc:end -->

<a id="sec-1"></a>

## 1. Introduction

<a id="sec-2"></a>

### 1.1 Purpose

Whyland is a Persian-language online academy. It sells and delivers video courses, publishes a blog, gives each customer a private learning area, and gives staff a permission-based admin panel for catalogue, commerce, content and site configuration.

<a id="sec-3"></a>

### 1.2 Scope of the delivered system

| Area | Delivered |
|---|---|
| Public site | Home, course catalogue and course page, blog, FAQ, contact, autocomplete search |
| Accounts | SMS OTP, password, Google, registration, password set/change/recover, profile |
| Commerce | Redis cart, coupons, order + payment + invoice, ZarinPal (sandbox-capable) and a local simulator |
| Learning | Enrollment after payment, protected video streaming, attachments, resume position, completion threshold |
| Engagement | Course/blog comments and replies, wishlist |
| Admin | Dashboard, sales report, catalogue, sections/episodes/media, users/instructors/roles, orders/payments/invoices/coupons, blog, FAQs, settings, health, global search, trash/restore, support tickets, departments/topics |
| Operations | Docker stack, migrations + seeding on startup, health probes, Prometheus metrics, OTLP traces/logs, Grafana dashboards |
| SMS | Standalone simulator service with API, panel and live feed |
| Support | Customer tickets with dynamic departments and topics, messages and attachments, staff reply/transfer, status and priority, a 7-day reopen window, the panel ticket queue and live SignalR updates |

<a id="sec-4"></a>

### 1.3 Definitions

| Term | Meaning |
|---|---|
| Course | Purchasable or free product containing sections and episodes |
| Episode | One lesson; video may be a protected stored MP4 or an external http(s) URL |
| Enrollment (`UserCourse`) | Proof of permanent access to a course, granted only after payment |
| Effective price | Course price after the course-level discount |
| Pending order | Created order waiting for the gateway; expires after the configured window |
| Permission key | Stable string such as `course.edit` used by every authorization check |
| Trash | Soft-deleted rows (`IsDeleted`) hidden from normal queries |
| Ticket | One customer's support conversation, with a sequential number and a lifecycle status |
| Department / topic | The answering unit and the issue topic; the topic decides the default priority |
| Reopen window | 7 days after closing during which a customer reply reopens the ticket |

<a id="sec-5"></a>

### 1.4 Actors

| Actor | Description |
|---|---|
| Visitor | Anonymous browser; can read published content |
| Customer | Signed-in account with the `User` role |
| Instructor | Staff role that writes courses |
| Admin | Staff role that operates the panel except authority management |
| Super admin | Seeded account holding every permission |
| Payment provider | ZarinPal API (sandbox by default) |
| SMS provider | The standalone simulator over its v1 API |
| Operator | Runs the containers; reads health, logs, metrics |
| Support agent | Account holding `ticket.reply` that answers, transfers or closes tickets |

<a id="sec-6"></a>

## 2. Overall description

<a id="sec-7"></a>

### 2.1 Product perspective

A modular monolith: one deployable web app plus one deployable SMS service. PostgreSQL is the system of record, Redis holds carts and cache, and the filesystem holds uploads. The web app renders server-side HTML; JavaScript is used for modal forms, the chart/dashboard, the player and autocomplete.

<a id="sec-8"></a>

### 2.2 Operating environment

- Linux containers (`aspnet:10.0`), PostgreSQL 18, Redis 8.
- Browser: modern evergreen browsers; RTL Persian UI with Jalali date display and Persian digit input accepted everywhere numeric.
- Deployment target: any Docker host; observability backends are optional.

<a id="sec-9"></a>

### 2.3 Design constraints

1. .NET 10 with nullable reference types enabled.
2. Domain layer has no persistence or framework dependency.
3. All money is `decimal` in Toman; no floating point.
4. Authorization is permission-key based; no role name is checked in business code.
5. Public media is never served from static files.
6. Every schema change is an EF Core migration.

<a id="sec-10"></a>

## 3. Functional requirements

Priorities: **M** mandatory, **S** should, **C** could.

<a id="sec-11"></a>

### 3.1 Public content

| ID | Requirement | Priority |
|---|---|---|
| FR-PUB-01 | The home page renders editable site settings, featured courses, amazing courses and latest posts. | M |
| FR-PUB-02 | The catalogue lists only `Published` courses and supports search, category, instructor, price mode, sort (`newest/oldest/cheapest/expensive/popular`), paging and up to 10 generic filter conditions. | M |
| FR-PUB-03 | A course page is reachable by slug; unpublished courses return 404 except to staff with `course.view`. | M |
| FR-PUB-04 | The course page shows curriculum, instructors, price/discount, FAQs, comments and the episode the viewer may play. | M |
| FR-PUB-05 | The blog lists published posts with category, search, sort and paging; an article page shows content and comments. | M |
| FR-PUB-06 | The FAQ page shows active site FAQs in display order. | M |
| FR-PUB-07 | Autocomplete returns published courses and posts, 6 for one scope and 5 per section for `all`. | S |
| FR-PUB-08 | The contact page is reachable at `/contact`. | C |
| FR-PUB-09 | Unknown routes and unauthorized public resources render branded 404/403/500 pages; a 401 is rendered as 404. | M |

<a id="sec-12"></a>

### 3.2 Accounts and authentication

| ID | Requirement | Priority |
|---|---|---|
| FR-AUTH-01 | Sign-in by SMS OTP: request a code, verify it, and either sign in or continue to registration. | M |
| FR-AUTH-02 | OTP codes are 6 digits, expire after 2 minutes, allow 5 attempts, and enforce a 60-second resend cooldown. | M |
| FR-AUTH-03 | Only a hash of the OTP is stored; used, expired and exhausted codes all return one generic error. | M |
| FR-AUTH-04 | A verified new phone receives a single-use registration ticket; completing registration creates the account and grants the `User` role. | M |
| FR-AUTH-05 | Password sign-in uses phone + password, is locked for 15 minutes after 5 consecutive failures, and never reveals whether the phone exists. | M |
| FR-AUTH-06 | A signed-in account can set a first password (binding a phone by SMS when it has none) and change an existing one. | M |
| FR-AUTH-07 | Password recovery sends a code and stores a new password in one confirmed step; the response does not reveal account existence. | M |
| FR-AUTH-08 | Google sign-in is available when both OAuth credentials are configured; it links by provider subject, links by verified e-mail to an existing account, or provisions a phone-less account. | S |
| FR-AUTH-09 | A provider picture may fill an empty avatar but never replaces an avatar the owner chose or deleted. | S |
| FR-AUTH-10 | The session is a 7-day sliding HTTP-only cookie; permissions are re-read at most once per minute. | M |
| FR-AUTH-11 | Sign-out clears the cookie and returns to the home page. | M |
| FR-AUTH-12 | Auth and password endpoints are rate-limited to 20 requests per 60 seconds per user or IP. | M |

<a id="sec-13"></a>

### 3.3 Profile and learning

| ID | Requirement | Priority |
|---|---|---|
| FR-PRO-01 | The profile dashboard shows identity, contact data and membership date. | M |
| FR-PRO-02 | The customer can edit first/last name, e-mail, Jalali birth date, gender and avatar. | M |
| FR-PRO-03 | Purchased courses are listed with progress, 6 per page. | M |
| FR-PRO-04 | The wishlist is listed 6 per page and can be edited from the profile and the course page. | M |
| FR-PRO-05 | Payment history and invoices are visible to their owner; another account's invoice returns 404. | M |
| FR-PRO-06 | An invoice can be downloaded as PDF rendered from its stored snapshot. | S |
| FR-LRN-01 | A protected video is streamed only to an owner, a free-preview viewer or staff with `course.view`. | M |
| FR-LRN-02 | External video URLs are validated as absolute http(s) before redirecting. | M |
| FR-LRN-03 | Protected attachments are downloadable only to an owner or staff. | M |
| FR-LRN-04 | The player's position is stored (clamped to 0…86400 s) and used to resume. | S |
| FR-LRN-05 | An episode counts as watched after the configured share of its duration (default 90%). | S |
| FR-LRN-06 | Media responses are private, uncacheable, same-origin and support range requests. | M |

<a id="sec-14"></a>

### 3.4 Cart, coupons and checkout

| ID | Requirement | Priority |
|---|---|---|
| FR-CART-01 | The cart is stored per account in Redis and survives web-process restarts. | M |
| FR-CART-02 | A course can be added once; a course already owned or not purchasable cannot be added. | M |
| FR-CART-03 | Every displayed price and total is computed server-side; browser-supplied amounts are ignored. | M |
| FR-CART-04 | A coupon code is stored as text and re-evaluated on every pricing pass (dates, usage limit, minimum subtotal). | M |
| FR-CART-05 | Invalid lines and coupons are pruned from the stored cart and reported. | S |
| FR-CHK-01 | Checkout requires a non-empty cart, a positive payable amount and a phone number on the account. | M |
| FR-CHK-02 | Paying creates a pending order with frozen line prices and a pending payment attempt, then redirects to the gateway. | M |
| FR-CHK-03 | A pending order expires after 30 minutes (configurable) and is cancelled by a sweep every 60 seconds. | M |
| FR-CHK-04 | Coupon usage is reserved conditionally and released when the attempt fails or expires. | M |
| FR-CHK-05 | The callback is idempotent; a successful payment is only accepted after provider verification. | M |
| FR-CHK-06 | On success, enrollment is granted once per course and an invoice is issued once. | M |
| FR-CHK-07 | A payment confirmed after the order window is recorded but grants no access and issues no invoice; the case is logged as an error. | M |
| FR-CHK-08 | `BankGateway` and `SnappPay` are settled by the local simulator; only `ZarinPal` contacts a provider (sandbox by default). | M |

<a id="sec-15"></a>

### 3.5 Engagement and support

| ID | Requirement | Priority |
|---|---|---|
| FR-ENG-01 | A signed-in user can comment on a published course or post, and reply to a comment on the same target. | M |
| FR-ENG-02 | A user can delete only their own comment. | M |
| FR-ENG-03 | Favorites are unique per user and course; duplicate intent is not an error shown to the user. | S |
| FR-TKT-01 | A customer lists their tickets at `/profile/tickets` with a status filter and paging, and opens a new ticket at `/profile/tickets/new` by picking an active department and topic. | M |
| FR-TKT-02 | A new ticket gets a sequential number from the database sequence, copies the priority from its topic, and starts as `Open` with the customer's first message. | M |
| FR-TKT-03 | The conversation renders at `/profile/tickets/{id:guid}`; each message holds up to 4000 characters and up to 3 attachments (default 5 MB, jpeg/png/webp/pdf). | M |
| FR-TKT-04 | A customer sees only their own tickets; another customer's ticket returns 404, and an attachment is served only with ticket ownership or `ticket.view`. | M |
| FR-TKT-05 | A customer reply moves an `Answered` ticket to `CustomerReplied`; a closed ticket reopens automatically with a new reply inside 7 days and refuses the reply after that window. | M |
| FR-TKT-06 | The panel queue at `/Admin/Support/Tickets` supports search, the generic filter and status shortcuts; the details page answers as staff, changes priority, transfers department/topic and closes. | M |
| FR-TKT-07 | Departments and topics are managed at `/Admin/Support/Departments` with ordering, activation and trash; a department or topic that still holds an open ticket cannot be deleted. | M |
| FR-TKT-08 | Ticket creation, new messages and state changes are pushed live over SignalR at `/hubs/support` to the customer and the staff, and refresh the badge counters. | S |

<a id="sec-16"></a>

### 3.6 Admin panel

| ID | Requirement | Priority |
|---|---|---|
| FR-ADM-01 | Every admin page requires `dashboard.view`; each page declares a view permission; each write handler declares create/edit/delete. | M |
| FR-ADM-02 | List screens use server-side paging, sorting, search and a generic field/operator/value filter picker. | M |
| FR-ADM-03 | Courses support create/edit with image, category/instructor relations, pricing, discount, display status and flags. | M |
| FR-ADM-04 | Categories (max depth 3, max 3 children per parent) support ordering, activation and trash. | M |
| FR-ADM-05 | Sections, episodes, attachments and course FAQs are managed inside a course, with ordering. | M |
| FR-ADM-06 | Episodes accept an uploaded MP4 (≤500 MB, ≤24 h) or an external video URL. | M |
| FR-ADM-07 | Users can be created, edited, role-assigned, activated/deactivated; the super admin cannot be deactivated. | M |
| FR-ADM-08 | Instructor profiles can be created and edited, including images and banking profile fields. | M |
| FR-ADM-09 | Non-system roles can be created, renamed, deleted and granted permissions; system roles are protected. | M |
| FR-ADM-10 | Orders, payments and invoices are read-only; invoices expose detail and PDF only. | M |
| FR-ADM-11 | Coupons support percentage/fixed value, minimum amount, usage limit, date window and activation. | M |
| FR-ADM-12 | Blog posts/categories and site FAQs support CRUD, ordering, activation and trash. | M |
| FR-ADM-13 | Comments are moderated per course or per post (read/delete only). | M |
| FR-ADM-14 | Site settings are edited by group (General, Home, SEO, Contact), including image uploads. | M |
| FR-ADM-15 | The dashboard shows live KPIs, a six-month Jalali revenue chart, recent orders/users and quick links. | S |
| FR-ADM-16 | Global search is scoped by the caller's permissions and links to the target page with filters applied. | S |
| FR-ADM-17 | The sales report aggregates paid revenue over a selectable period. | S |
| FR-ADM-18 | The system-health page renders the same probes as the orchestrator. | S |
| FR-ADM-19 | Deleted rows appear in a trash page with restore, and purge where the module supports it. | M |

<a id="sec-17"></a>

### 3.7 SMS service

| ID | Requirement | Priority |
|---|---|---|
| FR-SMS-01 | A key-protected v1 API sends raw text or renders a template with typed parameters. | M |
| FR-SMS-02 | Templates support create/read/update/delete, activation and declared `{{placeholders}}`. | S |
| FR-SMS-03 | Sent messages and inbound requests are queryable by recipient/status/template. | S |
| FR-SMS-04 | The panel requires its own credentials and shows live traffic over SignalR. | S |
| FR-SMS-05 | Storage is in-memory and bounded; retention is configurable. | M |

<a id="sec-18"></a>

## 4. Business rules

| ID | Rule |
|---|---|
| BR-01 | A course is free exactly when `Price` is null; otherwise it must be > 0. |
| BR-02 | Percentage discount is 0–100; fixed discount cannot exceed the price and requires a paid course. |
| BR-03 | A category tree is at most 3 levels deep and 3 children wide; deactivating a parent deactivates its branch. |
| BR-04 | Only published content is publicly discoverable; staff preview requires `course.view`. |
| BR-05 | An order is payable only while `Pending` and before `ExpiresAt`. |
| BR-06 | Course access is granted once per (user, course) and only after a verified successful payment. |
| BR-07 | An invoice is issued once per order and is immutable. |
| BR-08 | A coupon use is reserved at order creation and released on failure/expiry. |
| BR-09 | System roles and the super admin account cannot be removed from the panel in a way that locks the panel out. |
| BR-10 | Soft-deleted rows are invisible to ordinary queries; only trash pages see them. |
| BR-11 | Every account receives the `User` role on creation. |
| BR-12 | Personal data collected is limited to name, e-mail, phone, birth date, gender and avatar. |
| BR-13 | A topic must belong to the department a ticket is transferred to; an inactive department or topic is refused for new transfers. |
| BR-14 | A staff reply is refused on a closed ticket; a department transfer keeps the status unchanged so the ticket keeps its queue position. |
| BR-15 | Messages and attachments are immutable and have no soft delete; soft delete applies only to tickets, departments and topics. |
| BR-16 | A message body is required; a message without text is refused even when a file is attached. |

<a id="sec-19"></a>

## 5. Non-functional requirements

<a id="sec-20"></a>

### 5.1 Security

| ID | Requirement |
|---|---|
| NFR-SEC-01 | Passwords and OTPs are stored only as BCrypt hashes. |
| NFR-SEC-02 | All state-changing form posts use antiforgery tokens; token-less JSON endpoints verify same-origin. |
| NFR-SEC-03 | Cookies are HTTP-only, `SameSite=Lax`, and `Secure` outside Development. |
| NFR-SEC-04 | Every admin write is authorized server-side by a permission key, not by hiding UI. |
| NFR-SEC-05 | Protected media is never served statically; responses are `private, no-store`, `nosniff`, `CORP: same-origin`. |
| NFR-SEC-06 | Uploads are validated by content signature/decode, type allowlist and size ceiling; names are server-generated. |
| NFR-SEC-07 | User text is sanitized on binding: plain text strips markup; rich text keeps an explicit allowlist; credential fields are untouched. |
| NFR-SEC-08 | Rate limits apply to auth, media and coupon endpoints. |
| NFR-SEC-09 | Secrets never live in tracked files; compose reads them from `.env`. |
| NFR-SEC-10 | Errors shown to users carry no stack trace, storage path or provider credential. |

<a id="sec-21"></a>

### 5.2 Performance and capacity

| ID | Requirement |
|---|---|
| NFR-PERF-01 | List screens page on the server; no admin table loads an unbounded result. |
| NFR-PERF-02 | Requests slower than 1 s, handlers slower than 500 ms and SQL slower than 250 ms are logged as warnings. |
| NFR-PERF-03 | Redis is optional for availability: the site browses without it, with degraded cart/cache. |
| NFR-PERF-04 | The default request-body ceiling is derived from the larger of video (500 MB) and attachment (100 MB) limits plus 1 MB of multipart framing. |
| NFR-PERF-05 | Playback supports HTTP range requests so seeking does not re-download the file. |

<a id="sec-22"></a>

### 5.3 Reliability and data integrity

| ID | Requirement |
|---|---|
| NFR-REL-01 | Payment settlement, enrollment and invoice issuance happen in one transaction. |
| NFR-REL-02 | Order state transitions are atomic (`TryMarkPaid`, `TryMarkFailed`, `TryCancelIfExpired`), so overlapping callbacks/sweeps cannot double-settle. |
| NFR-REL-03 | Seeders are idempotent and never truncate data. |
| NFR-REL-04 | Migrations run automatically at startup. |
| NFR-REL-05 | A failed gateway verification never grants access. |

<a id="sec-23"></a>

### 5.4 Maintainability

| ID | Requirement |
|---|---|
| NFR-MNT-01 | Layer dependencies point inward; the domain has no infrastructure reference. |
| NFR-MNT-02 | XML documentation is present on public members and the build is clean with `GenerateDocumentationFile=true`. |
| NFR-MNT-03 | CSharpier is the formatter; the pinned tool version is in `dotnet-tools.json`. |
| NFR-MNT-04 | Configuration is strongly typed in options classes with documented defaults. |

<a id="sec-24"></a>

### 5.5 Usability and localization

| ID | Requirement |
|---|---|
| NFR-UX-01 | The UI is Persian and RTL; numbers accept Persian/Arabic digits and are normalized. |
| NFR-UX-02 | Dates are displayed in Jalali; storage remains UTC. |
| NFR-UX-03 | Admin actions return a uniform `{isSuccess, message}` envelope that modals render as toasts. |
| NFR-UX-04 | A denied permission is reported as an action-level message, not as a broken page. |

<a id="sec-25"></a>

### 5.6 Observability and operations

| ID | Requirement |
|---|---|
| NFR-OBS-01 | `/health/live`, `/health/ready` and `/health` exist; readiness requires PostgreSQL and writable storage. |
| NFR-OBS-02 | `/metrics` exposes Prometheus data when enabled. |
| NFR-OBS-03 | Traces, metrics and logs can ship over OTLP to a single endpoint. |
| NFR-OBS-04 | Every log line for a request includes method, path without query, status, duration, trace id and user id when signed in. |
| NFR-OBS-05 | The admin panel exposes the same health report and links to Grafana. |

<a id="sec-26"></a>

## 6. Data requirements

- Nine schemas: `identity`, `catalog`, `commerce`, `learning`, `blog`, `interactions`, `settings`, `support`, `content`.
- All business tables carry audit columns (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`).
- Identifiers are `long` sequences for catalogue entities and `Guid` for users and a few aggregates; the wire format is a single scalar.
- Soft delete is available on catalogue, content, commerce read entities, roles and permissions; enrollment/progress/favorites use natural uniqueness instead.
- Detailed tables and invariants: [Whyland-Entities.md](Whyland-Entities.md).

<a id="sec-27"></a>

## 7. Interfaces

| Interface | Contract |
|---|---|
| Browser ↔ web | Server-rendered HTML, form posts with antiforgery, JSON endpoints for tables/autocomplete/editor uploads |
| Web ↔ SMS | `POST /api/v1/sms/send` with `X-Sms-Api-Key`; JSON provider-style response |
| Web ↔ ZarinPal | v4 `payment/request.json` and `payment/verify.json`; amount in Toman (`IRT`); codes 100/101 treated as paid |
| Web ↔ PostgreSQL | Npgsql / EF Core + Dapper |
| Web ↔ Redis | StackExchange.Redis |
| Browser ↔ web (SignalR) | Cookie-authenticated hub at `/hubs/support`: `TicketMessageReceived`, `TicketStateChanged`, `SupportInboxUpdated` and badge counters |
| Web ↔ collector | OTLP gRPC for logs/traces/metrics |
| Operations ↔ web | `/health*`, `/metrics` |

<a id="sec-28"></a>

## 8. Out of scope (current version)

1. Multi-vendor or instructor payouts.
2. Refunds, partial refunds and cancellation of paid orders.
3. Subscriptions, memberships or recurring billing.
4. Email delivery, email verification and marketing campaigns.
5. Real SMS carrier integration (the service is a simulator).
6. S3/CDN storage adapters.
7. Multi-currency and tax calculation (invoice tax is fixed at 0).
8. Sequential episode locking across a course (`EpisodeWatchStatus.Locked` exists but is not enforced by a gating rule).
9. Offline/mobile apps and a public JSON API for third parties.
10. Distributed background processing or a durable job queue.
11. Search engine integration (PostgreSQL text matching is used).
12. Custom domains, theming per tenant or white-labeling.

<a id="sec-29"></a>

## 9. Acceptance summary

The system is accepted when, on a clean database:

1. `docker compose up --build` starts all services and `/health/ready` is healthy.
2. Migrations and seeds run automatically; the super admin can sign in.
3. A customer can register by OTP, add a course, apply a coupon, pay through the configured gateway (or simulator), and immediately see the course in `/Profile/Courses`.
4. The paid order produces exactly one payment, one enrollment per course and one invoice; replaying the callback changes nothing.
5. An unpaid order is cancelled after its window and its coupon use is released.
6. A non-owner receives 403/404 for protected video, attachment and invoice.
7. Staff permissions gate every admin page and write action; a denied action is reported without breaking the page.
8. Content published in the panel appears on the public site; hidden content returns 404.
9. Logs, traces and metrics reach the configured collector, and the health page reflects dependency state.
10. A customer opens a ticket and staff answers it; the message arrives without a page refresh, and a closed ticket reopens automatically on a customer reply inside 7 days.

# Whyland — Authentication and Google Sign-In Setup

> Covers all three sign-in paths (SMS OTP, password, Google), account creation, recovery, roles/permissions and the exact Google Cloud configuration this code expects.

<!-- toc:start -->
## Contents

- [1. How authentication is wired](#sec-1)
- [2. Enabling Google sign-in](#sec-2)
  - [2.1 Create an OAuth client](#sec-3)
  - [2.2 Provide the credentials](#sec-4)
  - [2.3 Optional profile details](#sec-5)
  - [2.4 What the OAuth handler requests](#sec-6)
- [3. Google sign-in flow](#sec-7)
- [4. SMS OTP flow](#sec-8)
- [5. Password flows](#sec-9)
  - [5.1 Sign-in](#sec-10)
  - [5.2 First password](#sec-11)
  - [5.3 Change password](#sec-12)
  - [5.4 Forgot password](#sec-13)
- [6. Accounts created by the seeder](#sec-14)
- [7. Roles and permissions](#sec-15)
  - [7.1 Seeded roles](#sec-16)
  - [7.2 Permission keys](#sec-17)
  - [7.3 How a request is authorized](#sec-18)
  - [7.4 Managing access in the panel](#sec-19)
- [8. Security checklist for deployments](#sec-20)
- [9. Troubleshooting](#sec-21)

---

<!-- toc:end -->

<a id="sec-1"></a>

## 1. How authentication is wired

| Concern | Implementation |
|---|---|
| Session | Cookie authentication, scheme `Cookies`; login path `/Account/Login`, access denied `/Account/AccessDenied` |
| Lifetime | 7 days, sliding expiration; `HttpOnly`; `SameSite=Lax`; `Secure` only outside Development |
| Claims | `NameIdentifier` = user GUID, `Name` = full name, one `permissions` claim per effective key, plus `permissionsCheckedAt` |
| Permission refresh | `PermissionClaimRefresh` re-reads keys when the stamp is older than 1 minute; a failed read keeps the existing claims |
| Authorization | Dynamic policies: any permission key is a policy name (`PermissionPolicyProvider`); `AdminPanelAccess` requires `dashboard.view` |
| External provider | Custom OAuth handler `Google` plus a temporary cookie scheme `Whyland.External` (10 minutes) |
| Password storage | BCrypt hash; accounts created by OTP/Google may have no hash |
| OTP storage | Hash only, with expiry, max attempts and resend cooldown |
| Rate limiting | Whole `AccountController` and `PasswordController` share the `auth` budget (20 requests / 60 s per user or IP) |

<a id="sec-2"></a>

## 2. Enabling Google sign-in

Google is registered only when **both** `Auth:GoogleClientId` and `Auth:GoogleClientSecret` are non-empty. Otherwise the login page renders no Google button and startup logs one informational warning. This is a supported configuration, not an error.

<a id="sec-3"></a>

### 2.1 Create an OAuth client

1. Open <https://console.cloud.google.com/apis/credentials>.
2. **Create credentials → OAuth client ID → Web application**.
3. Add the authorized redirect URIs that match how you run the app:

| Run mode | Redirect URI |
|---|---|
| Docker Compose (`http://localhost:5000`) | `http://localhost:5000/signin-google` |
| `dotnet run` http profile (`:5182`) | `http://localhost:5182/signin-google` |
| `dotnet run` https profile (`:7010`) | `https://localhost:7010/signin-google` |
| Debug compose (`:5182`) | `http://localhost:5182/signin-google` |

The callback path is fixed in code: `options.CallbackPath = "/signin-google"`.

4. Publish the OAuth consent screen. In **Testing** mode only listed test users can sign in; add every Google account you will test with.

<a id="sec-4"></a>

### 2.2 Provide the credentials

Docker Compose (`compose.yaml` and `compose.debug.yaml` read these):

```dotenv
WHYLAND_GOOGLE_CLIENT_ID=....apps.googleusercontent.com
WHYLAND_GOOGLE_CLIENT_SECRET=...
```

Local run — either user-secrets (recommended):

```bash
cd src/Whyland.Web
dotnet user-secrets set "Auth:GoogleClientId" "<id>"
dotnet user-secrets set "Auth:GoogleClientSecret" "<secret>"
```

or environment variables:

```bash
export Auth__GoogleClientId="<id>"
export Auth__GoogleClientSecret="<secret>"
```

Never commit either value.

<a id="sec-5"></a>

### 2.3 Optional profile details

`Auth:GoogleReadPersonalDetails=true` adds two restricted scopes
(`user.birthday.read`, `user.gender.read`) and calls
`https://people.googleapis.com/v1/people/me?personFields=birthdays,genders`.
When enabled, a first Google sign-in can fill `UserProfile.BirthDate` and `Gender`. If the scopes are not granted, sign-in still succeeds with names, e-mail and picture only.

<a id="sec-6"></a>

### 2.4 What the OAuth handler requests

Scopes: `openid`, `email`, `profile` (+ the two optional scopes).
Endpoints:

- Authorization: `https://accounts.google.com/o/oauth2/v2/auth`
- Token: `https://oauth2.googleapis.com/token`
- UserInfo: `https://openidconnect.googleapis.com/v1/userinfo`

Because .NET 10's OAuth handler no longer calls the user-info endpoint itself, `OnCreatingTicket` fetches the profile with the handler's backchannel, then runs the claim mappings (`sub`, `email`, `given_name`, `family_name`, `picture`, `email_verified`). If the profile cannot be read, the identity stays empty and the callback refuses the sign-in (fail closed).

<a id="sec-7"></a>

## 3. Google sign-in flow

```
GET  /Account/ExternalChallenge?provider=Google
  → Challenge("Google") with RedirectUri=/Account/ExternalCallback
  → Google consent + redirect to /signin-google
  → temporary principal stored in cookie "whyland.external" (10 min)
GET  /Account/ExternalCallback
  → reads and signs out the temporary scheme
  → builds ExternalIdentityDto (provider, subject, email, email_verified, names, picture, birthdate, gender)
  → ExternalLoginCallbackCommand
```

Account resolution inside `ExternalLoginCallbackCommandHandler`:

1. **Existing provider link** (`Provider` + `ProviderKey`): load the user; refuse if missing or inactive.
2. **No link, but a verified e-mail already belongs to an account**: attach a new `ExternalLogin` to that account, preserving its phone, password, roles and profile choices.
3. **No match**: create a new account with no phone and no password, using the provider names (or the e-mail local part when no given name was released), then grant the `User` role.
4. **Profile sync**: a provider picture is downloaded once and stored locally through the normal image pipeline. It fills an empty avatar only. `UserProfile.AvatarIsUserChoice` protects an uploaded or deliberately deleted avatar. Birthday/gender fill only blank fields.
5. The auth cookie is issued with the effective permission keys.

Unverified e-mail is never used to attach a Google identity to an existing account. Deactivated accounts are refused on every path.

<a id="sec-8"></a>

## 4. SMS OTP flow

```
POST /Account/SendCode          { phoneNumber }
POST /Account/VerifyCode        { phoneNumber, code }
POST /Account/CompleteRegistration { ticket, firstName, lastName, password? }
```

- Numbers are normalized to `09xxxxxxxxx` (Persian/Arabic digits accepted).
- A code is 6 digits, valid 2 minutes, 5 attempts, 60-second resend cooldown (`Auth` section).
- The code is stored only as a BCrypt hash and is burned after success or when attempts run out.
- Existing active account → cookie issued. New phone → a single-use, short-lived `RegistrationTicket` (in-memory) is returned; step 3 consumes it and creates the account.
- The ticket is the *only* proof of phone ownership; it is validated server-side and consumed once.
- Unknown, used, expired and exhausted codes all return one generic error to prevent enumeration.
- The three JSON endpoints require a same-origin `Origin`/`Referer`; requests with neither are rejected with 403.

<a id="sec-9"></a>

## 5. Password flows

<a id="sec-10"></a>

### 5.1 Sign-in

`POST /Account/LoginWithPassword` → phone + password. Generic failure for unknown phone, missing hash, wrong password and disabled account. Consecutive failures lock password sign-in for 15 minutes after 5 attempts (`Auth:PasswordMaxFailedAttempts`, `PasswordLockoutMinutes`). Successful login records `LastLoginAt` and clears the counters.

<a id="sec-11"></a>

### 5.2 First password

`GET/POST /Password/SetPassword` (signed in). If the account has no phone (typical Google account), the page first asks for a number and an SMS code (`SendPhoneCode` / `VerifyPhoneCode`), then stores the password. The user id always comes from the cookie.

<a id="sec-12"></a>

### 5.3 Change password

`GET/POST /Password/Change` (signed in, account already has a hash): current password + new password.

<a id="sec-13"></a>

### 5.4 Forgot password

`GET/POST /Password/Forgot` sends a recovery code to the number with a response that does **not** reveal whether an account exists. `POST /Password/ForgotConfirm` verifies the code and stores the new password in one step. The code purpose is `OtpPurpose.PasswordReset`, so login codes cannot be reused here.

<a id="sec-14"></a>

## 6. Accounts created by the seeder

The infrastructure seeder creates one super admin from configuration:

| Setting | Default |
|---|---|
| `Admin:PhoneNumber` | `09120000000` |
| `Admin:Email` | `admin@whyland.local` (contact only, never used to sign in) |
| `Admin:FirstName` / `LastName` | `Whyland` / `Admin` |
| `Admin:Password` | `Whyland@1234` — used only while creating the account |

If the phone is blank, already belongs to another account, or the names violate the entity rules, no admin is created and a warning is logged. An existing admin's password is never overwritten. Password sign-in is **phone-only**, which is why a missing phone means the account cannot be used.

<a id="sec-15"></a>

## 7. Roles and permissions

<a id="sec-16"></a>

### 7.1 Seeded roles

| Role | Purpose | Seeded permissions |
|---|---|---|
| `SuperAdmin` | Repairs the panel; holds every permission. Cannot be deactivated from the users page. | All |
| `Admin` | Runs catalogue, content, accounts and commerce, but does not hand out authority. | Dashboard, courses/categories CRUD, users CRUD, orders/payments/invoices view, coupons CRUD, blogs/blog-categories CRUD, site FAQs CRUD, comments view/delete, settings view/edit |
| `Instructor` | Writes courses and reads the catalogue. | Dashboard, courses view/create/edit, categories view |
| `User` | Every account gets it on creation. | No admin permissions |

<a id="sec-17"></a>

### 7.2 Permission keys

`dashboard.view`, `course.view|create|edit|delete`, `category.*`, `user.*`, `role.*`, `permission.*`, `order.view`, `payment.view`, `invoice.view`, `coupon.*`, `blog.*`, `blogcategory.*`, `faq.*`, `comment.view|delete`, `setting.view|edit`.

<a id="sec-18"></a>

### 7.3 How a request is authorized

1. The cookie principal carries permission claims.
2. `AdminPanelAccess` checks `dashboard.view` for every admin-area page.
3. `[HasPermission("...")]` on a page model requires that key.
4. Each write handler calls `DenyUnlessAsync(Permissions.X.Create/Edit/Delete)`, returning a JSON 403 the modal can show.
5. Media endpoints re-check `course.view` (staff preview) rather than trusting the admin area gate.
6. Permission claims are refreshed at most once a minute, so role changes take effect without forcing a new sign-in.

<a id="sec-19"></a>

### 7.4 Managing access in the panel

- `/Admin/Authorization/Roles` creates/renames/deletes non-system roles and assigns permission keys.
- `/Admin/Users` creates accounts, edits details, assigns roles and toggles active state. System roles cannot be renamed or deleted.
- Deleting a role or account is a soft delete; trash pages expose restore/purge where implemented.

<a id="sec-20"></a>

## 8. Security checklist for deployments

- [ ] Replace the seeded admin password immediately.
- [ ] Set `Auth:GoogleClientId` / `Secret` from secrets, not JSON.
- [ ] Run behind HTTPS in non-Development; the cookie becomes `Secure`.
- [ ] Use a non-default `WHYLAND_POSTGRES_PASSWORD`, `WHYLAND_SMS_API_KEY`, panel password and Grafana password.
- [ ] Keep `Auth:GoogleReadPersonalDetails` off unless the consent screen is approved for those scopes.
- [ ] Restrict `/metrics` and Grafana/Loki/Tempo/Prometheus to trusted networks (compose already binds them to `127.0.0.1`).
- [ ] Configure reverse-proxy limits in addition to the in-process rate limiter.

<a id="sec-21"></a>

## 9. Troubleshooting

| Symptom | Check |
|---|---|
| `redirect_uri_mismatch` | The URI in Google Cloud must exactly match scheme/host/port + `/signin-google`. |
| Google button missing | Both client id and secret must be set; restart after changing configuration. |
| Callback returns to `/Account/Login` with a warning | Temporary external cookie expired (10 min), was blocked, or the user-info call failed. Check the log line “External sign-in ticket could not be read”. |
| “External principal carried no subject id” | UserInfo endpoint unreachable or returned no `sub`; verify outbound HTTPS access. |
| Google account signs in but has no admin access | It was provisioned as a normal `User`; assign a role in `/Admin/Users`. |
| Password login says invalid credentials for a Google-created account | That account has no password hash; use Google or set a password from `/Password/SetPassword`. |
| Admin locked out | Wait for the lockout window or clear `LockoutUntilUtc`/`FailedLoginAttempts` in the database; the seeded super admin is not exempt from lockout. |
| OTP SMS never arrives | Check the SMS service health and the `SmsProvider:ApiKey` / `SmsService:ApiKey` match; the dev stub logs instead of sending. |

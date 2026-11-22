# Authentication, accounts and sign-in setup

Everything below runs without any credentials except where a section says otherwise. Every statement
here is written against the current implementation, not against the SRS wish-list; where the two
differ on purpose, the difference is called out.

## 1. Sign-in methods

| Method | Route | Needs configuration |
| --- | --- | --- |
| Phone + OTP (first sign-in also registers) | `POST /Account/SendCode`, `POST /Account/VerifyCode`, `POST /Account/CompleteRegistration` | SMS provider (`SmsProvider:*`) |
| Password | `POST /Account/LoginWithPassword` — the phone number, never an e-mail address | — |
| Google | `GET /Account/ExternalChallenge` → `GET /Account/ExternalCallback` | Google OAuth client |
| Recovery (forgot password) | `/Password/Forgot` → code by SMS → `ForgotConfirm` on the same page (anonymous) | SMS provider + `SMS-OTP-001` template |
| Set first password | `/Password/SetPassword` (signed in) | SMS provider + `SMS-OTP-001` template once the account still has no phone |
| Change password | `/Password/Change` (signed in) | — |
| Bind a phone from the profile | `POST /Password/SendPhoneCode` + `POST /Password/VerifyPhoneCode` (signed in, profile edit page) | SMS provider + `SMS-OTP-001` template |

Tunables live under the `Auth` section (`src/Whyland.Web/appsettings.json`): `OtpCodeLength`,
`OtpExpiryMinutes`, `OtpMaxAttempts`, `OtpResendCooldownSeconds`, `OtpSmsTemplateCode`,
`PasswordMinLength`, `PasswordMaxFailedAttempts`, `PasswordLockoutMinutes`.

**Phone numbers, not e-mail addresses, are the identifiers.** Signing in with a password and
recovering a forgotten password both look the account up by `Users.PhoneNumber`; an e-mail address is
only a hint carried on the row and is never proof of anything. `Users.PhoneNumber` is nullable so a
Google account can exist without one, and every column is unique only when it is present.

## 2. Three password responsibilities, three pages

They are deliberately separate and never substitute for one another:

| Page | Who | Proves | Touches the phone number? |
| --- | --- | --- | --- |
| `Forgot` | anonymous, cannot sign in | the six-digit code texted to the account's number | no |
| `SetPassword` | signed in, **no password yet** | the SMS code for the number being bound | binds it, once |
| `Change` | signed in, **already has a password** | the current password | never |

`GET /Password/SetPassword` and `GET /Password/Change` redirect to each other according to the stored
account state (`GetPasswordPageStateQuery`), so opening the wrong one is not an error — and the
commands re-check the same state server-side, so a hand-crafted POST cannot use one flow as the other
(`Auth.AlreadyHasPassword` / `Auth.PasswordNotSet`).

`/Password/Forgot` is one page in two stages: it asks for the number, texts a code of the
`PasswordReset` purpose, and stores the new password as soon as that code is proved. **There is no
reset-link flow and no `PasswordResetToken` table** (the older SRS text still mentions one). Nothing
that could be replayed ever leaves the server. The three OTP purposes (`Login`, `PhoneBinding`,
`PasswordReset`) are separate rows, so a code can only ever be spent on the flow that issued it.

Password attempts are throttled per account: `PasswordMaxFailedAttempts` failures lock the account for
`PasswordLockoutMinutes` (`Users.FailedLoginAttempts`, `Users.LockoutUntilUtc`).

## 3. The seeded super admin

The first start creates one administrator, and every part of it comes from the `Admin` configuration
section — changing the number is a settings edit, never a code edit:

```json
"Admin": {
  "PhoneNumber": "0912000000",
  "Email": "admin@whyland.local"
}
```

* `Admin:PhoneNumber` is what you type on the password tab of the login page. The seeder normalizes
  it exactly like the login flow does, so the two always match.
* The account is recognized by the `SuperAdmin` **role**, not by a username (the `User` entity has no
  username column). Rotate the number in configuration and the next start moves the existing account
  to it; if the new number already belongs to someone else the account keeps its current one and a
  warning is logged.
* `Admin:Password` (default `Whyland@1234`) is hashed **only while the account is being created** — a
  restart never overwrites a password. Rotate it on `/Password/Change`.
* Leave `Admin:PhoneNumber` empty and no administrator is created; a warning says why.
* Override either value without touching a committed file:
  `dotnet user-secrets set "Admin:PhoneNumber" "091xxxxxxxxx" --project src/Whyland.Web`, or
  `Admin__PhoneNumber` in the container environment.

`InfrastructureSeeder` also seeds the role catalogue (`SuperAdmin`, `Admin`, …), all
`Permissions.*` keys from `Whyland.Application/Common/Authorization/Permissions.cs`, and the
permission sets of the seeded roles. It is idempotent: a restart only adds keys that are missing.

## 4. Where the phone number comes from

The phone number exists for one purpose: delivering the recovery code when a password is forgotten.
So it is collected only when a password is created, and an account that never sets one is never
asked for it.

* Phone + OTP sign-in binds the number as it always did.
* Google sign-in provisions a **phone-less** account and signs the user straight in — no number, no
  OTP round trip, no intermediate step.
* `/Password/SetPassword` shows a phone + code block only when the account has no verified number yet
  (`RequiresPhoneNumber`). The code is sent by `POST /Password/SendPhoneCode` and stored as an OTP row
  with purpose `PhoneBinding`.
* The profile edit page (`/Profile/Edit`) exposes the same pair of endpoints: a read-only phone field
  once a number is bound, and a "verify" button that binds one before it is locked.
* Login OTPs and binding OTPs are separate rows (`OtpRequests.Purpose`), so a binding code can never
  authenticate a sign-in and a login code can never bind a number.
* A number that is already bound stays bound: neither `Change` nor `SetPassword` nor the profile form
  can swap it, precisely so it cannot silently become the recovery channel of a different account.
  `UpdateProfileCommand` deliberately has no phone parameter.

## 5. Enabling Google sign-in

Each person running this repository uses their own OAuth client. The client secret cannot be
shipped inside a public repo — it would let anyone spend the owner's quota and Google usually
blocks such a key.

1. Open <https://console.cloud.google.com/apis/credentials> in your own project.
2. Configure the **OAuth consent screen** and then **Publish** it (app status: *In production*).
   While the screen is in *Testing*, Google refuses everyone except the addresses listed under
   *Test users* and the browser comes back with `403: access_denied`.
3. **Create credentials → OAuth client ID → type: Web application.**
4. Add the *Authorized redirect URI* that matches how you run the app (see the table below), and
   the matching *Authorized JavaScript origins*.
5. Put the two values where the app will read them (next section). Never commit them.

### Redirect URI by run mode

| Run mode | URL | Redirect URI to register |
| --- | --- | --- |
| `dotnet run --project src/Whyland.Web --launch-profile https` | `https://localhost:7010` | `https://localhost:7010/signin-google` |
| `dotnet run --project src/Whyland.Web --launch-profile http` | `http://localhost:5182` | `http://localhost:5182/signin-google` |
| `docker compose up` (`compose.yaml`) | `http://localhost:5000` | `http://localhost:5000/signin-google` |
| `docker compose -f compose.yaml -f compose.debug.yaml up` | `http://localhost:5182` | `http://localhost:5182/signin-google` |

The port must match exactly; Google compares the whole URI, not the host name alone.

### Where to put the credentials

Local runs (`dotnet run`) — user secrets, tied to `UserSecretsId` in `Whyland.Web.csproj`:

```bash
dotnet user-secrets set "Auth:GoogleClientId" "xxxxxxxx.apps.googleusercontent.com" --project src/Whyland.Web
dotnet user-secrets set "Auth:GoogleClientSecret" "GOCSPX-xxxxxxxx" --project src/Whyland.Web
dotnet user-secrets list --project src/Whyland.Web   # verify
```

Container runs (`docker compose`) — copy `.env.example` to `.env` and fill in:

```bash
WHYLAND_GOOGLE_CLIENT_ID=xxxxxxxx.apps.googleusercontent.com
WHYLAND_GOOGLE_CLIENT_SECRET=GOCSPX-xxxxxxxx
```

`.env` is git-ignored; `compose.yaml` and `compose.debug.yaml` pass both values to the container as
`Auth__GoogleClientId` / `Auth__GoogleClientSecret`.

## 6. What a Google sign-in does to the account

### 6.1 Finding or creating the local account

The callback (`ExternalLoginCallbackCommandHandler`) resolves the Google subject (`sub`) to an
`ExternalLogins` row and then, in this order:

| Situation | Result |
| --- | --- |
| `ExternalLogins` already has the `(Google, sub)` pair | sign the linked account in |
| No link, but Google returned a **verified** e-mail (`email_verified = true`) that belongs to an existing account | create the `ExternalLogins` row for that account and sign it in — **no new user** |
| No link and no verified e-mail match | create a new account, then link it |

Two rules matter here:

* **The link is made on the verified e-mail only.** Google's `email_verified` claim is mapped to
  `ExternalIdentityDto.EmailVerified` (`urn:google:email_verified`), and an unverified address is
  never used for matching: anyone can put an arbitrary address on a Google account, so matching it
  would hand them someone else's account.
* **A new account keeps its e-mail.** When no local account exists, the new row is created *with* the
  address (clipped to `User.MaxEmailLength`); earlier versions dropped it, which is why a duplicate
  account used to appear "without an e-mail".

### 6.2 Filling the profile

Every sign-in opens the account's `UserProfiles` row and fills it only where the field is still empty:

| Profile field | Source |
| --- | --- |
| `Avatar` | the `picture` claim of the OpenID user-info (always requested) |
| `BirthDate` | the `birthdays` field of the People API, **opt-in** (see below) |
| `Gender` | the `genders` field of the People API, **opt-in** (see below) |

The first name, last name and e-mail live on `Users`, not on the profile (s5.1.1). Anything Google
did not release stays empty, and the owner enters it in the edit-profile form.

Avatar rules, in order:

1. **Google's generated letter picture is never stored.** Google no longer returns an `isDefault`
   flag, and the letter avatar is an ordinary PNG behind `/a/default-user`, so the download is
   decoded and analysed (`RemoteImageFetcher.IsGeneratedLetterAvatar`): a 4-bit colour bucket count
   over a sampled grid, accepted as a placeholder when there are ≤ 24 buckets and one colour covers
   ≥ 35 % of the samples. A `/a/default-user` address is rejected before downloading at all. When the
   picture is recognized as a placeholder, nothing is written — no file, no URL.
2. **A picture the owner uploaded is never replaced.** `UserProfiles.AvatarIsUserChoice` is set by
   `SetAvatarByOwner` (upload or explicit removal) and from then on Google never touches `Avatar`.
3. **A removed picture stays removed.** Removing an avatar counts as a user choice, so the next
   Google sign-in does not put a picture back.
4. Google's picture is only used to fill an **empty** avatar, and only on the first sign-in that
   actually carries one. The second and later sign-ins never overwrite it, because the first one
   filled the column.

The same rules apply to `InstructorProfiles.ProfileImage`, which the profile/instructor commands keep
in sync.

### 6.3 Reading the birthday and gender (optional)

Google does **not** return the birthday or the gender in its OpenID user-info response. They are only
available from the [People API](https://developers.google.com/people), which needs two restricted
scopes. Because a consent screen that has not approved those scopes refuses the whole sign-in, they
are off by default:

1. Enable the **People API** in the same Google Cloud project.
2. Add `https://www.googleapis.com/auth/user.birthday.read` and
   `https://www.googleapis.com/auth/user.gender.read` to the OAuth consent screen (they are
   *sensitive/restricted* scopes, so a production screen needs Google's review; *Testing* works for
   the listed test users).
3. Turn the read on:

```bash
dotnet user-secrets set "Auth:GoogleReadPersonalDetails" "true" --project src/Whyland.Web
```

or `Auth__GoogleReadPersonalDetails=true` in the container environment. If the call is refused (the
scopes were not granted), sign-in still succeeds with the names, the e-mail and the picture, and the
birthday and gender simply stay empty. When Google hides the year of the birthday (`0000`), the value
is not a calendar date and is skipped.

## 7. When the keys are absent

Nothing breaks: the Google provider is not registered at all, the login page renders no Google
button, and startup logs one line saying sign-in with Google is disabled.

## 8. How the flow is protected

- The external principal lands in a separate 10-minute cookie (`Whyland.External`) and is dropped as
  soon as the callback has read it.
- `(Provider, ProviderKey)` is unique, so one Google subject can never point at two local accounts.
- Linking by e-mail requires `email_verified`; an unverified address creates a separate account
  instead of merging.
- Recovery codes are stored as bcrypt hashes exactly like login codes, are single-use, expire after
  `OtpExpiryMinutes`, allow `OtpMaxAttempts` guesses and are burned when the SMS is not delivered. Only
  an account that already has a number can be recovered, and that number was verified when the first
  password was set — so a password cannot be taken over silently.
- Neither an OTP code nor a password ever reaches the log; request logging writes the path without its
  query string.

## 9. Not implemented yet

* The SRS requirement "a phone number is required before purchase" (s5.5) has no code path: there is
  no checkout or order creation yet, so nothing enforces it. It belongs to the commerce phase.
* There is no e-mail verification or e-mail-based sign-in, by design: e-mail is metadata, the phone
  number is the identity.

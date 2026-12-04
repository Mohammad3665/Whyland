# Whyland — SMS Service and API

> `Whyland.Sms` is a standalone ASP.NET Core service that simulates an SMS provider. It stores messages in memory, renders templates, exposes a versioned JSON API for the web app, and hosts a cookie-authenticated panel with a live feed. It sends nothing to a real carrier.

<!-- toc:start -->
## Contents

- [1. Service layout](#sec-1)
- [2. Configuration](#sec-2)
- [3. Authentication](#sec-3)
- [4. API — `/api/v1/sms`](#sec-4)
  - [4.1 `POST /send`](#sec-5)
  - [4.2 Error codes](#sec-6)
  - [4.3 Template contract](#sec-7)
  - [4.4 Web-app integration](#sec-8)
- [5. Panel](#sec-9)
- [6. Storage and limitations](#sec-10)
- [7. Troubleshooting](#sec-11)

---

<!-- toc:end -->

<a id="sec-1"></a>

## 1. Service layout

| Part | Where |
|---|---|
| API host and panel | `src/Whyland.Sms` (own Dockerfile, port `5090`) |
| Typed client used by the web app | `src/Whyland.Sms.Provider` (`SmsProviderClient`, Refit-based) |
| Web-app sender | `src/Whyland.Infrastructure/Services/WhylandSmsService.cs` behind `ISmsService` |
| Store | `InMemorySmsStore` (bounded, thread-safe) |
| Live feed | `SmsPanelHub` at `/hubs/sms` |

<a id="sec-2"></a>

## 2. Configuration

```json
"SmsService": {
  "ApiKey": "",
  "MaxStoredMessages": 5000,
  "MaxMessageLength": 700,
  "PanelUsername": "panel",
  "PanelPassword": "dev-panel-password"
}
```

| Key | Effect |
|---|---|
| `ApiKey` | Required for every `/api/v1/sms/*` call, sent as `X-Sms-Api-Key`. Empty disables the API with a logged configuration error. |
| `MaxStoredMessages` | Upper bound for stored messages **and** stored requests; oldest entries are trimmed. Must be > 0. |
| `MaxMessageLength` | Maximum rendered message length; must be > 0. Default 700 characters. |
| `PanelUsername` / `PanelPassword` | Cookie-panel credentials. Both must be set for the panel to accept sign-in. |

The web app side:

```json
"Sms": { "Provider": "WhylandSms" },
"Auth": { "OtpSmsTemplateCode": "SMS-OTP-001" },
"SmsProvider": {
  "BaseUrl": "http://localhost:5090",
  "ApiKey": "dev-only-sms-key",
  "TimeoutSeconds": 15
}
```

In Docker, the API key and panel credentials must be the same on both sides; `compose.yaml` reads them from `.env` as `WHYLAND_SMS_API_KEY`, `WHYLAND_SMS_PANEL_USERNAME` and `WHYLAND_SMS_PANEL_PASSWORD`, then injects `SmsService__*` and `SmsProvider__ApiKey` into the containers.

<a id="sec-3"></a>

## 3. Authentication

- **API**: the `X-Sms-Api-Key` header is compared in constant time against `SmsService:ApiKey`. Missing or wrong → `401` with `Sms.Unauthorized` in the provider-style body.
- **Panel**: forms sign-in against `PanelUsername`/`PanelPassword`, then issue a cookie. API calls never use the panel cookie and panel pages never accept the API key.
- The key and password never appear in logs or responses.

<a id="sec-4"></a>

## 4. API — `/api/v1/sms`

All endpoints require the key and return JSON. Timestamps are UTC.

| Method | Path | Purpose |
|---|---|---|
| `POST` | `/send` | Send a raw message or render a template |
| `GET` | `/templates` | List templates |
| `GET` | `/templates/{code}` | One template |
| `POST` | `/templates` | Create a template |
| `PUT` | `/templates/{code}` | Update a template |
| `DELETE` | `/templates/{code}` | Delete a template (`204`; `404` if missing) |
| `GET` | `/messages?recipient=&status=&templateCode=&limit=` | Stored outbound messages (default 100) |
| `GET` | `/requests?recipient=&status=&limit=` | Inbound requests (default 100) |
| `GET` | `/requests/{requestId}` | One inbound request (`404` if missing) |
| `GET` | `/{messageId}` | One outbound message (`404` if missing) |

<a id="sec-5"></a>

### 4.1 `POST /send`

```json
{ "to": "09120000000", "message": "متن پیام" }
```

```json
{
  "to": "09120000000",
  "templateCode": "SMS-OTP-001",
  "parameters": { "code": "123456", "expirationMinutes": 2 }
}
```

Exactly one of `message` or `templateCode` must be supplied. `parameters` values are JSON values converted to the type the template declares.

Success:

```json
{ "success": true, "messageId": "…", "status": "Sent", "errorCode": null, "errorMessage": null }
```

Failure (non-2xx unless noted):

```json
{ "success": false, "messageId": null, "status": "Failed",
  "errorCode": "Sms.TemplateParameterMissing", "errorMessage": "…" }
```

Validation order: recipient → content presence/ambiguity → template existence → template active → parameter validation/render → non-empty result → length limit → store.

<a id="sec-6"></a>

### 4.2 Error codes

| Code | HTTP | Meaning |
|---|---|---|
| `Sms.Unauthorized` | 401 | Missing/wrong API key |
| `Sms.InvalidRecipient` | 400 | Recipient absent or not a phone number |
| `Sms.MissingContent` | 400 | Neither `message` nor `templateCode` |
| `Sms.AmbiguousContent` | 400 | Both supplied |
| `Sms.EmptyMessage` | 400 | Render produced an empty string |
| `Sms.MessageTooLong` | 400 | Longer than `MaxMessageLength` |
| `Sms.TemplateNotFound` | 404 | No template with that code |
| `Sms.TemplateDisabled` | 400 | Template exists but inactive |
| `Sms.TemplateParameterMissing` | 400 | A declared parameter was not sent |
| `Sms.TemplateParameterInvalid` | 400 | Value does not match the declared type |
| `Sms.UnknownTemplateParameter` | 400 | Body references an undeclared parameter |
| `Sms.InvalidTemplate` | 400/409 | Invalid template payload, or code already exists |
| `Sms.MessageNotFound` | 404 | No message with that id |
| `Sms.RequestNotFound` | 404 | No request with that id |

Callers must branch on these strings; they are part of the v1 contract.

The web app has its own transport layer codes (`SmsSendResult`): `Sms.Provider.Unauthorized`, `Sms.Provider.ServiceError`, `Sms.Provider.UnexpectedResponse`, `Sms.Provider.Transport`. A transport failure sets `DeliveryUnknown = true`, meaning the message may still have been stored; callers must not assume it was not sent.

<a id="sec-7"></a>

### 4.3 Template contract

```json
{
  "code": "SMS-OTP-001",
  "name": "تأیید شماره تلفن",
  "description": "…",
  "content": "کد تأیید شما: {{code}}\nاین کد تا {{expirationMinutes}} دقیقه معتبر است.",
  "isActive": true,
  "parameters": [
    { "name": "code", "type": "string", "description": "کد تأیید" },
    { "name": "expirationMinutes", "type": "integer", "description": "…" }
  ]
}
```

- Codes follow the editor's pattern (uppercase alphanumerics with dashes, e.g. `SMS-OTP-001`).
- Placeholders are `{{name}}`; every placeholder must be declared, and every declared parameter must be supplied with a value convertible to its type.
- `POST /templates` rejects a duplicate code with `409`.
- Seeded template: `SMS-OTP-001` (two parameters: `code`, `expirationMinutes`). Seeding only inserts it when missing, so operator edits survive restarts.

<a id="sec-8"></a>

### 4.4 Web-app integration

`WhylandSmsService` calls the typed client with:

```
templateCode = Auth:OtpSmsTemplateCode   (default SMS-OTP-001)
parameters   = code (string), expirationMinutes (Auth:OtpExpiryMinutes)
```

OTP delivery failure does not throw into the sign-in flow; the caller receives a failed `SmsSendResult`, which is logged. In Development the OTP is also visible in the web app log, so sign-in works without the SMS service.

<a id="sec-9"></a>

## 5. Panel

| Route | Page |
|---|---|
| `GET /Account/Login` | Sign-in form |
| `POST /Account/Login` | Validate credentials, issue cookie |
| `POST /Account/Logout` | Clear cookie |
| `GET /` or `/Dashboard` | Totals, recent messages and live feed |
| `GET /Templates` | Template list |
| `GET /Templates/Create` | New template form |
| `GET /Templates/Edit/{code}` | Edit form |
| `POST /Templates/Preview` | Render a preview from the form |
| `POST /Templates/Delete` | Delete a template |

The dashboard subscribes to `/hubs/sms`; the service pushes `messageStored` events to all panel clients when a message is recorded, so new sends appear without a refresh. Hub connections require the panel cookie.

<a id="sec-10"></a>

## 6. Storage and limitations

- Both messages and requests live in `InMemorySmsStore` only: restarting the service clears them. PostgreSQL is not used.
- Capacity is bounded by `MaxStoredMessages` for each collection; oldest entries are dropped first.
- There is no delivery report, no inbound carrier webhook and no actual network send: every accepted message is simply recorded with status `Sent`.
- Only one instance is meaningful; multiple replicas would each hold their own store and hub state.
- Template changes are also in memory and re-seeded on start, with the OTP template restored if deleted.
- Message bodies are stored as rendered text; parameters are not kept separately.

<a id="sec-11"></a>

## 7. Troubleshooting

| Symptom | Check |
|---|---|
| `401 Sms.Unauthorized` | `SmsService:ApiKey` and `SmsProvider:ApiKey` are equal and non-empty; the header is spelled `X-Sms-Api-Key` |
| `Sms.TemplateNotFound` | The template exists in the same instance; template state is per-process |
| Sign-in form rejects credentials | `PanelUsername`/`PanelPassword` are set (empty disables login) |
| Nothing arrives in the panel | `SmsProvider:BaseUrl` points at the running SMS container (`http://whyland-sms:8080` inside compose) |
| OTP never reaches the user | Inspect the SMS container log; in Development the OTP is printed by the web app |
| Messages disappeared | The service restarted; the store is in memory |

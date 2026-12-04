# وایلند — سرویس و API پیامک

> `Whyland.Sms` یک سرویس مستقل ASP.NET Core است که نقش ارائه‌دهنده پیامک را شبیه‌سازی می‌کند. پیام‌ها را در حافظه نگه می‌دارد، قالب رندر می‌کند، برای اپ وب API JSON نسخه‌دار ارائه می‌دهد و پنلی با احراز هویت کوکی و فید زنده دارد. هیچ پیامی به اپراتور واقعی نمی‌فرستد.

<!-- toc:start -->
## فهرست مطالب

- [۱. ساختار سرویس](#sec-1)
- [۲. تنظیمات](#sec-2)
- [۳. احراز هویت](#sec-3)
- [۴. API — `/api/v1/sms`](#sec-4)
  - [۴.۱ `POST /send`](#sec-5)
  - [۴.۲ کدهای خطا](#sec-6)
  - [۴.۳ قرارداد قالب](#sec-7)
  - [۴.۴ اتصال اپ وب](#sec-8)
- [۵. پنل](#sec-9)
- [۶. ذخیره‌سازی و محدودیت‌ها](#sec-10)
- [۷. عیب‌یابی](#sec-11)

---

<!-- toc:end -->

<a id="sec-1"></a>

## ۱. ساختار سرویس

| بخش | محل |
|---|---|
| میزبان API و پنل | `src/Whyland.Sms` (Dockerfile مستقل، پورت `5090`) |
| کلاینت typed اپ وب | `src/Whyland.Sms.Provider` (`SmsProviderClient`، مبتنی بر Refit) |
| فرستنده اپ وب | `src/Whyland.Infrastructure/Services/WhylandSmsService.cs` پشت `ISmsService` |
| Store | `InMemorySmsStore` (محدود، thread-safe) |
| فید زنده | `SmsPanelHub` روی `/hubs/sms` |

<a id="sec-2"></a>

## ۲. تنظیمات

```json
"SmsService": {
  "ApiKey": "",
  "MaxStoredMessages": 5000,
  "MaxMessageLength": 700,
  "PanelUsername": "panel",
  "PanelPassword": "dev-panel-password"
}
```

| کلید | اثر |
|---|---|
| `ApiKey` | برای هر فراخوانی `/api/v1/sms/*` الزامی است و به‌صورت `X-Sms-Api-Key` فرستاده می‌شود. خالی بودن API را با خطای configuration در لاگ غیرفعال می‌کند. |
| `MaxStoredMessages` | سقف پیام‌های ذخیره‌شده **و** درخواست‌های ذخیره‌شده؛ قدیمی‌ترها اول حذف می‌شوند. باید > ۰ باشد. |
| `MaxMessageLength` | حداکثر طول پیام رندرشده؛ باید > ۰ باشد. پیش‌فرض ۷۰۰ کاراکتر. |
| `PanelUsername` / `PanelPassword` | credential پنل کوکی. هر دو باید ست باشند تا پنل ورود بپذیرد. |

سمت اپ وب:

```json
"Sms": { "Provider": "WhylandSms" },
"Auth": { "OtpSmsTemplateCode": "SMS-OTP-001" },
"SmsProvider": {
  "BaseUrl": "http://localhost:5090",
  "ApiKey": "dev-only-sms-key",
  "TimeoutSeconds": 15
}
```

در Docker، کلید API و credential پنل باید دو طرف یکی باشند؛ `compose.yaml` آن‌ها را از `.env` با نام‌های `WHYLAND_SMS_API_KEY`، `WHYLAND_SMS_PANEL_USERNAME` و `WHYLAND_SMS_PANEL_PASSWORD` می‌خواند و به‌صورت `SmsService__*` و `SmsProvider__ApiKey` به کانتینرها می‌دهد.

<a id="sec-3"></a>

## ۳. احراز هویت

- **API**: هدر `X-Sms-Api-Key` در زمان ثابت با `SmsService:ApiKey` مقایسه می‌شود. غایب یا غلط → `401` با `Sms.Unauthorized` در بدنه به سبک ارائه‌دهنده.
- **پنل**: فرم با `PanelUsername`/`PanelPassword` وارد می‌شود و کوکی می‌گیرد. فراخوانی API هرگز از کوکی پنل استفاده نمی‌کند و صفحه پنل کلید API را نمی‌پذیرد.
- کلید و رمز هرگز در لاگ یا پاسخ نمی‌آیند.

<a id="sec-4"></a>

## ۴. API — `/api/v1/sms`

همه endpointها کلید می‌خواهند و JSON برمی‌گردانند. زمان‌ها UTC هستند.

| متد | مسیر | کار |
|---|---|---|
| `POST` | `/send` | ارسال پیام خام یا رندر قالب |
| `GET` | `/templates` | لیست قالب‌ها |
| `GET` | `/templates/{code}` | یک قالب |
| `POST` | `/templates` | ساخت قالب |
| `PUT` | `/templates/{code}` | ویرایش قالب |
| `DELETE` | `/templates/{code}` | حذف قالب (`204`؛ اگر نبود `404`) |
| `GET` | `/messages?recipient=&status=&templateCode=&limit=` | پیام‌های ارسالی ذخیره‌شده (پیش‌فرض ۱۰۰) |
| `GET` | `/requests?recipient=&status=&limit=` | درخواست‌های ورودی (پیش‌فرض ۱۰۰) |
| `GET` | `/requests/{requestId}` | یک درخواست ورودی (`404` اگر نبود) |
| `GET` | `/{messageId}` | یک پیام ارسالی (`404` اگر نبود) |

<a id="sec-5"></a>

### ۴.۱ `POST /send`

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

دقیقاً یکی از `message` یا `templateCode` باید داده شود. مقادیر `parameters` به نوعی که قالب اعلام کرده تبدیل می‌شوند.

موفق:

```json
{ "success": true, "messageId": "…", "status": "Sent", "errorCode": null, "errorMessage": null }
```

ناموفق (غیر-2xx مگر خلاف آن ذکر شود):

```json
{ "success": false, "messageId": null, "status": "Failed",
  "errorCode": "Sms.TemplateParameterMissing", "errorMessage": "…" }
```

ترتیب اعتبارسنجی: گیرنده → وجود/ابهام محتوا → وجود قالب → فعال بودن قالب → اعتبارسنجی/رندر پارامتر → نتیجه غیرخالی → سقف طول → ذخیره.

<a id="sec-6"></a>

### ۴.۲ کدهای خطا

| کد | HTTP | معنا |
|---|---|---|
| `Sms.Unauthorized` | 401 | کلید API غایب/غلط |
| `Sms.InvalidRecipient` | 400 | گیرنده غایب یا شماره نامعتبر |
| `Sms.MissingContent` | 400 | نه `message` و نه `templateCode` |
| `Sms.AmbiguousContent` | 400 | هر دو داده شده |
| `Sms.EmptyMessage` | 400 | رندر رشته خالی داد |
| `Sms.MessageTooLong` | 400 | بلندتر از `MaxMessageLength` |
| `Sms.TemplateNotFound` | 404 | قالب با آن کد نیست |
| `Sms.TemplateDisabled` | 400 | قالب هست اما غیرفعال |
| `Sms.TemplateParameterMissing` | 400 | پارامتر اعلام‌شده فرستاده نشده |
| `Sms.TemplateParameterInvalid` | 400 | مقدار با نوع اعلام‌شده نمی‌خواند |
| `Sms.UnknownTemplateParameter` | 400 | بدنه به پارامتر اعلام‌نشده اشاره می‌کند |
| `Sms.InvalidTemplate` | 400/409 | payload قالب نامعتبر یا کد تکراری |
| `Sms.MessageNotFound` | 404 | پیامی با آن شناسه نیست |
| `Sms.RequestNotFound` | 404 | درخواستی با آن شناسه نیست |

فراخواننده باید بر اساس این رشته‌ها شاخه بزند؛ بخشی از قرارداد v1 هستند.

اپ وب کدهای لایه انتقال خودش را دارد (`SmsSendResult`): `Sms.Provider.Unauthorized`، `Sms.Provider.ServiceError`، `Sms.Provider.UnexpectedResponse`، `Sms.Provider.Transport`. خطای انتقال `DeliveryUnknown = true` می‌دهد، یعنی ممکن است پیام ذخیره شده باشد؛ فراخواننده نباید فرض کند ارسال نشده.

<a id="sec-7"></a>

### ۴.۳ قرارداد قالب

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

- کدها الگوی ادیتور را رعایت می‌کنند (حروف بزرگ/عدد با خط تیره، مثل `SMS-OTP-001`).
- Placeholderها `{{name}}` هستند؛ هر placeholder باید اعلام شده باشد و هر پارامتر اعلام‌شده با مقدار قابل تبدیل به نوعش فرستاده شود.
- `POST /templates` کد تکراری را با `409` رد می‌کند.
- قالب سیدشده: `SMS-OTP-001` (دو پارامتر: `code`، `expirationMinutes`). سید فقط وقتی درج می‌کند که قالب نباشد، پس ویرایش اپراتور در ری‌استارت می‌ماند.

<a id="sec-8"></a>

### ۴.۴ اتصال اپ وب

`WhylandSmsService` کلاینت typed را این‌گونه صدا می‌زند:

```
templateCode = Auth:OtpSmsTemplateCode   (پیش‌فرض SMS-OTP-001)
parameters   = code (string), expirationMinutes (Auth:OtpExpiryMinutes)
```

خطای ارسال OTP به فلوی ورود throw نمی‌کند؛ فراخوان `SmsSendResult` ناموفق می‌گیرد که لاگ می‌شود. در Development خود OTP در لاگ اپ وب دیده می‌شود، پس ورود بدون سرویس پیامک هم کار می‌کند.

<a id="sec-9"></a>

## ۵. پنل

| مسیر | صفحه |
|---|---|
| `GET /Account/Login` | فرم ورود |
| `POST /Account/Login` | اعتبارسنجی credential و صدور کوکی |
| `POST /Account/Logout` | پاک کردن کوکی |
| `GET /` یا `/Dashboard` | جمع‌ها، پیام‌های اخیر و فید زنده |
| `GET /Templates` | لیست قالب‌ها |
| `GET /Templates/Create` | فرم قالب جدید |
| `GET /Templates/Edit/{code}` | فرم ویرایش |
| `POST /Templates/Preview` | رندر پیش‌نمایش از فرم |
| `POST /Templates/Delete` | حذف قالب |

داشبورد به `/hubs/sms` subscribe می‌کند؛ سرویس هنگام ثبت پیام رویداد `messageStored` را به همه کلاینت‌های پنل push می‌کند، پس ارسال جدید بدون refresh دیده می‌شود. اتصال hub کوکی پنل می‌خواهد.

<a id="sec-10"></a>

## ۶. ذخیره‌سازی و محدودیت‌ها

- پیام‌ها و درخواست‌ها فقط در `InMemorySmsStore` هستند: ری‌استارت سرویس آن‌ها را پاک می‌کند. PostgreSQL استفاده نمی‌شود.
- ظرفیت با `MaxStoredMessages` برای هر مجموعه محدود است؛ قدیمی‌ترها اول حذف می‌شوند.
- گزارش تحویل، webhook ورودی اپراتور و ارسال واقعی شبکه وجود ندارد: هر پیام پذیرفته‌شده فقط با وضعیت `Sent` ثبت می‌شود.
- فقط یک instance معنا دارد؛ چند replica هر کدام store و hub state خودشان را دارند.
- تغییر قالب‌ها هم در حافظه است و در start دوباره سید می‌شود، با بازگرداندن قالب OTP اگر حذف شده باشد.
- بدنه پیام به‌صورت متن رندرشده ذخیره می‌شود؛ پارامترها جدا نگه داشته نمی‌شوند.

<a id="sec-11"></a>

## ۷. عیب‌یابی

| نشانه | بررسی |
|---|---|
| `401 Sms.Unauthorized` | `SmsService:ApiKey` و `SmsProvider:ApiKey` مساوی و غیرخالی باشند؛ هدر `X-Sms-Api-Key` است |
| `Sms.TemplateNotFound` | قالب در همان instance وجود دارد؛ وضعیت قالب per-process است |
| فرم ورود credential را رد می‌کند | `PanelUsername`/`PanelPassword` ست باشند (خالی ورود را غیرفعال می‌کند) |
| چیزی در پنل نمی‌آید | `SmsProvider:BaseUrl` به کانتینر در حال اجرا اشاره کند (داخل compose: `http://whyland-sms:8080`) |
| OTP به کاربر نمی‌رسد | لاگ کانتینر پیامک را ببینید؛ در Development خود اپ وب OTP را چاپ می‌کند |
| پیام‌ها ناپدید شدند | سرویس ری‌استارت شده؛ store در حافظه است |

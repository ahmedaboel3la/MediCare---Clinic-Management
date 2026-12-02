# T29 – تجهيز Azure + CI/CD

الدليل ده بيجهّز كل حاجة على Azure مرة واحدة. بعدها أي push على `main` بيتعمله Build و Test و Deploy لوحده
عن طريق GitHub Actions (`.github/workflows/ci-cd.yml`).

> ⏱️ حوالي 30–45 دقيقة. محتاج اشتراك Azure (مثلاً Azure for Students) و صلاحية **Admin** على الـ repo
> (إضافة Secrets على GitHub محتاجة Admin، فلو مش عندك، أحمد صاحب الـ repo يعمل الخطوة 7).

## الموارد اللي هنعملها

| المورد | الاستخدام في المشروع | الـ Tier المقترح |
|---|---|---|
| Resource Group `rg-medicare` | يجمع كل الموارد (ومسحه بيمسحهم كلهم) | — |
| Azure SQL Database `medicare-db` | الداتابيز | **Free offer** (Serverless) |
| App Service `medicare-<اسمك>` | تشغيل الموقع (.NET 10، Linux) | **B1** (أو F1 للتجربة) |
| Azure SignalR Service `medicare-signalr` | الإشعارات اللحظية (T18 / T22) | **Free_F1** |
| Storage Account `medicarestorage<رقم>` | ملفات التحاليل والأشعة (T24) | Standard LRS |

> 📍 اختار نفس الـ Region لكل الموارد (مثلاً **West Europe** أو أي Region متاح في اشتراكك).
> 💸 اتأكد من الأسعار قبل ما تختار Tier مدفوع، وامسح الـ Resource Group بعد التسليم لو مش محتاجه.

---

## 1) Resource Group
Azure Portal ← **Resource groups** ← **Create** ← الاسم `rg-medicare` ← **Review + create**.

## 2) Azure SQL
1. **SQL databases** ← **Create**.
2. Resource group: `rg-medicare` — Database name: `medicare-db`.
3. Server: **Create new** ← اسم زي `medicare-sql-<اسمك>` ← Authentication: **Use SQL authentication** ← اكتب Admin login و Password (احفظهم عندك، **ماتبعتهمش في الجروب**).
4. لو ظهر **Apply offer (Free)** دوس عليه.
5. Networking: **Public endpoint** ← فعّل **Allow Azure services and resources to access this server** ← Create.
6. بعد ما يخلص: افتح الداتابيز ← **Connection strings** ← انسخ **ADO.NET** وحط الباسورد مكان `{your_password}`.

## 3) App Service
1. **App Services** ← **Create** ← **Web App**.
2. Name: `medicare-<اسمك>` (ده اللي هيبقى `https://medicare-<اسمك>.azurewebsites.net`).
3. Publish: **Code** — Runtime stack: **.NET 10** — OS: **Linux** — Pricing plan: **B1**.
4. Create.
5. بعد ما يخلص: **Settings ← Configuration ← General settings**:
   - **Web sockets**: On
   - **HTTPS Only**: On
   - **SCM Basic Auth Publishing Credentials**: On (لازم عشان ملف الـ Publish Profile في الخطوة 6)
   - Save.

## 4) Azure SignalR Service
1. **SignalR** ← **Create** ← Name: `medicare-signalr` ← Pricing tier: **Free_F1** ← Service mode: **Default** ← Create.
2. افتح المورد ← **Keys** ← انسخ **Primary Connection string**.

## 5) Storage Account (Blob)
1. **Storage accounts** ← **Create** ← Name: `medicarestorage<رقم>` (حروف صغيرة وأرقام بس) ← Redundancy: **LRS** ← Create.
2. افتح المورد ← **Access keys** ← انسخ **Connection string** (key1).
3. الـ container اسمه `medical-documents` والكود بيعمله لوحده أول مرة (private).

## 6) إعدادات الـ App Service (الأسرار مكانها هنا، مش في الكود)

App Service ← **Settings ← Environment variables**:

**App settings** (تبويب App settings ← Add لكل سطر):

| Name | Value |
|---|---|
| `Database__MigrateOnStartup` | `true` |
| `Azure__SignalR__ConnectionString` | من الخطوة 4 |
| `AzureStorage__ConnectionString` | من الخطوة 5 |
| `AzureStorage__ContainerName` | `medical-documents` |
| `SeedAdmin__Email` / `SeedAdmin__Password` / `SeedAdmin__FullName` | أول حساب Admin بيتعمل لوحده (باسورد قوي، وغيّره بعد أول دخول) |
| `SendGrid__ApiKey` / `SendGrid__FromEmail` / `SendGrid__FromName` | من أمنية حسن (T26) |
| `Twilio__AccountSid` / `Twilio__AuthToken` / `Twilio__PhoneNumber` | من أمنية حسن (T26) |

**Connection strings** (تبويب Connection strings ← Add):

| Name | Value | Type |
|---|---|---|
| `DefaultConnection` | الـ ADO.NET من الخطوة 2 | **SQLAzure** |

ثم **Apply** ← Confirm (الموقع بيعمل Restart).

> `__` (شرطتين) = `:` في `appsettings.json`. يعني `Azure__SignalR__ConnectionString` = `Azure:SignalR:ConnectionString`.
> `Database__MigrateOnStartup = true` بيخلّي الموقع يعمل الجداول ويحدّثها على Azure SQL أول ما يشتغل (T34).

## 7) ربط GitHub بـ Azure

1. App Service ← **Overview** ← **Download publish profile** (ملف `.PublishSettings`). ⚠️ ده **سر**: ماترفعوش في الـ repo وماتبعتوش في الجروب.
2. GitHub ← الـ repo ← **Settings ← Secrets and variables ← Actions**:
   - تبويب **Secrets** ← **New repository secret**: Name `AZURE_WEBAPP_PUBLISH_PROFILE` ← Value: افتح الملف بـ Notepad وانسخ **كل** اللي فيه.
   - تبويب **Variables** ← **New repository variable**: Name `AZURE_WEBAPP_NAME` ← Value: اسم الـ App Service (من غير `.azurewebsites.net`).
3. امسح ملف الـ publish profile من جهازك بعد ما تحطه.

## 8) أول Deploy
- GitHub ← **Actions** ← **CI/CD** ← **Run workflow** على `main` (أو اعمل push/merge على `main`).
- لو كله أخضر: افتح `https://medicare-<اسمك>.azurewebsites.net`.
- لو الموقع طلّع Error: App Service ← **Log stream** بيوريك الخطأ.

---

## الـ Pipeline بيعمل إيه

```
push / PR على main
   └─ Build & test (أي PR لازم يعدّي هنا)
        ├─ dotnet restore / build (Release)
        ├─ dotnet test   ← لو أي test فشل، مفيش deploy
        └─ dotnet publish (على main بس)
   └─ Deploy to Azure (على main بس، وبعد ما AZURE_WEBAPP_NAME يتضاف)
        └─ azure/webapps-deploy ← App Service
```

## الكود بيختار إزاي بين Local و Azure

| الإعداد | فاضي (جهازك) | متحدد (Azure) |
|---|---|---|
| `Azure:SignalR:ConnectionString` | SignalR جوه التطبيق | Azure SignalR Service |
| `AzureStorage:ConnectionString` | الملفات على الديسك (`Uploads/`) | Azure Blob Storage |
| `Database:MigrateOnStartup` | Migrate في Development بس | Migrate كل ما الموقع يشتغل |

يعني محدش في الفريق محتاج يغيّر حاجة على جهازه.

## مسح كل حاجة بعد التسليم
Resource groups ← `rg-medicare` ← **Delete resource group** (بيمسح كل الموارد ومش بيرجع).

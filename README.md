# Yajes Plus

> **Developers / AI: start with [docs/NEXT-STEPS.md](docs/NEXT-STEPS.md)** — what was really done (merged PRs, releases) and everything still left, plus the owner's rules.


**Send WhatsApp messages to your customers from your Windows PC, and find new customers on Google Maps.**

| Overview | نظرة عامة |
|---|---|
| ![Overview in English](docs/screenshots/home-en.png) | ![Overview in Arabic](docs/screenshots/home-ar.png) |

[English](#-what-it-does) · [عربي](#-بالعربي)

---

## ✨ What it does

- ⚡ **Send in one page** – paste or import the numbers, write the message, press Send. Progress, pause / stop and "send again to the ones not sent" stay on the same page.
- 📣 **Campaigns** – write one message and send it to many customers or groups, at a safe pace. Send now, or schedule it once, daily or weekly.
- 👥 **Contacts** – bring numbers in from Excel or CSV, paste them, or pull them from WhatsApp. Repeated numbers are removed for you.
- 🗺️ **Leads** – search Google Maps by business type and city, and add the numbers to your contacts.
- 💬 **Auto reply** – answer common messages by your own rules, or with an AI service using your own key.
- 🛡️ **Safety** – one switch pauses all sending; daily limit; nobody gets the same campaign twice.
- 🙋 **Customers who asked to stop** – a reply like STOP or إلغاء stops campaign messages to that customer; each message can end with a short stop line; ready Saudi occasion templates (Ramadan, Eids, National Day, Founding Day).
- 💾 **Backup** – your contacts, lists, templates and settings in one file, restored on a new PC in one step.
- 🌐 Arabic and English. Your data stays on your PC.

## ✅ What you need

- 💻 Windows 10 or 11
- 🧩 Microsoft Edge WebView2 Runtime (already part of Windows 11)
- 🌍 Internet
- 📱 WhatsApp on your phone (you link it once by scanning a QR code)
- 🔑 A Yajes Plus license key
- 🟢 Google account: **optional**, only for the Google extras (save to Google Contacts, Calendar reminders, Google Sheets)
- 🗺️ The first Google Maps search downloads one extra part (about 400 MB), once

## ⬇️ Install

1. Download `YajesPlus-<version>.msi` from the [latest release](https://github.com/samie3/YajesPlus-/releases/latest) (or from [plus.yaajes.com](https://plus.yaajes.com/)).
2. Double-click it. If Windows shows **"Windows protected your PC"**, click **More info → Run anyway**. (The app is not digitally signed yet, so Windows warns. Download it only from the two places above; how to check the file: [docs/INSTALL-WINDOWS.md](docs/INSTALL-WINDOWS.md).)
3. It installs for you only, no admin needed, and adds Desktop and Start menu shortcuts.
4. Open Yajes Plus, enter your license key, then go to **Accounts** and scan the QR code with WhatsApp on your phone (**Settings → Linked devices**).

📘 Full guide: [docs/USER-GUIDE.md](docs/USER-GUIDE.md)

## 🔄 Updates

- The app checks for a new version by itself shortly after it starts.
- Or open **Settings → About → Check for updates**, then **Install update**. The app closes, updates and opens again.
- Your contacts, messages, campaigns and settings stay as they are. From 1.0.22 they live in `%LOCALAPPDATA%\YajesPlus\Data` (your Windows user only); the first start of 1.0.22 copies them from `C:\ProgramData\YajesPlus` and keeps that folder as a backup.
- What changed in each version: [docs/release-notes](docs/release-notes/)

## 🔗 Works together

Use **Yaajes Data** or **Yaajes Automation** to collect business numbers, then send them WhatsApp messages with Yajes Plus:

1. In Yaajes Data, click **Export Excel** (or CSV). In Yaajes Automation, open **Results → Export phones** (a text file, one number per line).
2. In Yajes Plus, open **Contacts → Import file** and pick that file. Or copy the numbers and use the paste icon on the **Overview** page.
3. Yajes Plus finds the phone column by itself and removes repeated numbers.

> ℹ️ The business name comes in as an extra column, not as the contact's name, so `[NAME]` in a message stays empty for these contacts.

## 🛟 Help

- 🌐 Website: [plus.yaajes.com](https://plus.yaajes.com/) · [English](https://plus.yaajes.com/en/)
- 📘 Guide: [docs/USER-GUIDE.md](docs/USER-GUIDE.md)
- ✉️ Email: i3bdsami@gmail.com
- ⚠️ WhatsApp's rules apply. Message people who expect to hear from you, and keep volumes small.

---

<div dir="rtl" lang="ar">

## 🇸🇦 بالعربي

**أرسل رسائل واتساب لعملائك من جهازك بويندوز، واعثر على عملاء جدد من خرائط Google.**

### ✨ ماذا يفعل

- ⚡ **الإرسال في صفحة واحدة**: الصق الأرقام أو استوردها، واكتب الرسالة، واضغط إرسال. التقدم والإيقاف و«أعد الإرسال لمن لم تصلهم» في الصفحة نفسها.
- 📣 **الحملات**: اكتب رسالة واحدة وأرسلها لعملاء أو مجموعات كثيرة بسرعة آمنة. الآن، أو بموعد مرة أو يوميًا أو أسبوعيًا.
- 👥 **جهات الاتصال**: استورد من Excel أو CSV، أو الصق الأرقام، أو اسحبها من واتساب. تُحذف الأرقام المكررة تلقائيًا.
- 🗺️ **العملاء المحتملون**: ابحث في خرائط Google حسب النشاط والمدينة، وأضف الأرقام إلى جهات الاتصال.
- 💬 **الرد التلقائي**: رد على الرسائل المتكررة بقواعدك، أو بخدمة ذكاء اصطناعي بمفتاحك الخاص.
- 🛡️ **الأمان**: زر واحد يوقف كل الإرسال، وحد يومي، ولا يستلم أحد الحملة نفسها مرتين.
- 🙋 **العملاء الذين طلبوا الإيقاف**: رد مثل «إلغاء» أو STOP يوقف رسائل الحملات لهذا العميل، ويمكن أن تنتهي كل رسالة بسطر إيقاف قصير، مع قوالب جاهزة للمناسبات السعودية (رمضان والعيدين واليوم الوطني ويوم التأسيس).
- 💾 **النسخ الاحتياطي**: جهات الاتصال والقوائم والقوالب والإعدادات في ملف واحد، تُستعاد على جهاز جديد بخطوة واحدة.
- 🌐 عربي وإنجليزي، وبياناتك تبقى على جهازك.

### ✅ ماذا تحتاج

- 💻 ويندوز 10 أو 11
- 🧩 WebView2 من مايكروسوفت (موجود في ويندوز 11)
- 🌍 إنترنت
- 📱 واتساب على جوالك (تربطه مرة واحدة بمسح رمز QR)
- 🔑 مفتاح ترخيص ياجس بلس
- 🟢 حساب Google **اختياري**، فقط لمزايا Google (جهات اتصال Google، تذكيرات التقويم، جداول Google)
- 🗺️ أول بحث في خرائط Google ينزّل جزءًا إضافيًا (حوالي 400 ميجابايت) مرة واحدة

### ⬇️ التثبيت

1. نزّل ملف `YajesPlus-<version>.msi` من [آخر إصدار](https://github.com/samie3/YajesPlus-/releases/latest) أو من [plus.yaajes.com](https://plus.yaajes.com/).
2. افتحه. إذا ظهرت رسالة **«تم حماية الكمبيوتر بواسطة Windows»** اضغط **مزيد من المعلومات ← تشغيل على أي حال** (البرنامج غير موقّع رقميًا بعد؛ نزّله فقط من المصدرين أعلاه، وطريقة التحقق من الملف في [docs/INSTALL-WINDOWS.md](docs/INSTALL-WINDOWS.md)).
3. يُثبَّت لحسابك فقط بدون صلاحيات مدير، ويضيف اختصارًا على سطح المكتب وقائمة ابدأ.
4. افتح البرنامج، أدخل مفتاح الترخيص، ثم من **الحسابات** امسح رمز QR بواتساب جوالك (**الإعدادات ← الأجهزة المرتبطة**).

### 🔄 التحديثات

- يبحث البرنامج عن إصدار جديد بنفسه بعد التشغيل بقليل.
- أو من **الإعدادات ← حول ← البحث عن تحديثات** ثم **تثبيت التحديث**؛ يُغلق ويتحدّث ويفتح من جديد.
- جهات الاتصال والرسائل والحملات والإعدادات تبقى كما هي.

### 🔗 العمل مع ياجس داتا وأتمتة ياجس

1. في **ياجس داتا** اضغط **تصدير Excel** (أو CSV). وفي **أتمتة ياجس** افتح **النتائج ← تصدير الأرقام** (ملف نصي، رقم في كل سطر).
2. في ياجس بلس افتح **جهات الاتصال ← استيراد ملف** واختر الملف، أو انسخ الأرقام واستخدم أيقونة اللصق في صفحة **نظرة عامة**.
3. يتعرّف ياجس بلس على عمود الجوال بنفسه ويحذف المكرر.

> ℹ️ اسم النشاط يدخل كعمود إضافي وليس كاسم جهة الاتصال، لذلك يبقى `[NAME]` فارغًا لهذه الأرقام.

### 🛟 المساعدة

- 🌐 الموقع: [plus.yaajes.com](https://plus.yaajes.com/)
- 📘 الدليل: [docs/USER-GUIDE.md](docs/USER-GUIDE.md)
- ✉️ البريد: i3bdsami@gmail.com
- ⚠️ شروط واتساب تنطبق. راسل من يتوقع رسالتك، وابدأ بأعداد قليلة.

</div>

---

## 🛠️ For developers

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
![Version](https://img.shields.io/badge/version-1.0.28-0b7265)

Start with [docs/HANDOFF.md](docs/HANDOFF.md).

### Download files

- **Installer (recommended):** `YajesPlus-<version>.msi`. Installs for the current user without admin rights and adds Desktop and Start menu shortcuts.
- **Portable:** `YajesPlus-<version>.zip`. Unzip the whole folder and run `YajesPlus.exe` from it.
- Each release also has `SHA256SUMS.txt` and the `update.json` manifest used by in-app updates.
- Requirements: Windows 10 or 11 with the WebView2 Evergreen Runtime (included with Windows 11). The build is not code-signed yet, so Windows SmartScreen may warn on first launch; [docs/INSTALL-WINDOWS.md](docs/INSTALL-WINDOWS.md) (EN + AR) explains the warning, the official download places and how to check the file against `SHA256SUMS.txt`. The MSI carries the publisher (Yajes), icon, description and support / update links that Windows shows in Settings › Apps.

### Features in detail

- **Campaigns** to contacts or groups, with message variants, variables such as `[NAME]` and `[DATE]`, pacing and live progress.
- **Contacts** from Excel, CSV, pasted numbers or your WhatsApp account, with automatic de-duplication.
- **Leads** from Google Maps with saved searches, a daily refresh and CSV export.
- **Auto reply and AI reply** with rule-based answers and any OpenAI-compatible model, local or hosted. API keys are encrypted with Windows DPAPI.
- **Toolbox**: group finder and joiner, member extraction, number checker, account warm-up, broadcasts, templates, schedules and more.
- **Safety Center**: pause all automation, a send cooldown and a daily message cap shared by every tool.

### More screenshots

| Campaigns | Tools |
|---|---|
| ![Campaigns](docs/screenshots/campaigns-en.png) | ![Tools](docs/screenshots/tools-en.png) |

### Building from source

Requirements: Windows, the .NET 8 SDK (or newer) with the .NET Framework 4.8 targeting pack, and PowerShell 7.

```powershell
pwsh tools\gosom\fetch-gosom.ps1                 # once: downloads the Google Maps engine payload (not stored in Git)
python tools\gosom\pack-engine.py               # packs it into the zip the app downloads on first Google Maps use
dotnet build YajesPlus.csproj -c Release -p:RequireMapsEngine=true
```

The Google Maps engine (about 400 MB) is not in the installer. The app downloads `YajesPlus-MapsEngine-*.zip` once, from the release that `YajesPlus/ReleaseFeed.cs` points to, checks it against the SHA-256 compiled into `YajesPlus.exe`, and keeps it in `%LOCALAPPDATA%\YajesPlus\maps-engine`. Release builds attach that zip to the GitHub release.

The app is written to `bin\Release\net48\`. To package it:

```powershell
dotnet tool install --global wix --version 6.0.2
pwsh Installer\make-wxs.ps1 -Src bin\Release\net48 -Out Installer\YajesPlus.wxs -Icon app.ico -Version 1.0.28 -EngineId 1.30.1-1248
wix build Installer\YajesPlus.wxs -ext WixToolset.Util.wixext -o YajesPlus-1.0.28.msi -arch x86
```

The [Build Yajes Plus](.github/workflows/build-msi.yml) workflow does all of this on every push to a `release/**` branch and on pull requests, and uploads the MSI, ZIP, Google Maps engine zip, checksums and update manifest as artifacts.

### Project layout

| Path | Contents |
|---|---|
| `YajesPlus/` | Application code. `YajesForm.*.cs` holds the commands behind each page. |
| `YajesPlus/WebUI/` | The interface: `index.html`, `app.js`, `i18n.js`, `styles.css` and one script per tool in `pages/`. |
| `YajesPlus/GoogleMaps/` | Google Maps search runner, storage and daily schedule. |
| `languages/` | Strings for the remaining native dialogs. |
| `lib/`, `assets/` | Third-party libraries, helper executables, templates and data files copied next to the app. |
| `Installer/` | WiX source generator for the per-user MSI. |
| `tools/gosom/` | Scripts that build and pack the Google Maps engine download. |

App data lives in `%LOCALAPPDATA%\YajesPlus\Data` (per Windows user, since 1.0.22; up to 1.0.21 it was `C:\ProgramData\YajesPlus`, which the first start of 1.0.22 copies and keeps as a backup). Paths are defined in `YajesPlus/AppPaths.cs`. Most exports are saved to `Documents\Yajes Plus\Exports`.

### Notes

- WhatsApp's Terms of Service apply to automation. Keep volumes reasonable and message people who expect to hear from you.
- Status posting, telephony and direct Google account sync depend on external services and are not part of this build.

### License

© Yajes Plus. All rights reserved. Bundled third-party components keep their own licenses; the Google Maps engine ([gosom/google-maps-scraper](https://github.com/gosom/google-maps-scraper)) is MIT-licensed and its notices come with the engine download. WhatsApp Web sending uses [WPPConnect wa-js](https://github.com/wppconnect-team/wa-js) (Apache-2.0, notice in `wa/LICENSE-wa-js.txt`), and the phone number ranges in `YajesPlus/Contacts/PhoneMetadata.cs` come from [Google libphonenumber](https://github.com/google/libphonenumber) (Apache-2.0, notice in the file).

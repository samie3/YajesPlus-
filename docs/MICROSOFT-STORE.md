# Yajes Plus in the Microsoft Store

Every build now also makes a Store package (`YajesPlus-<version>.msixupload`, CI artifact `yajes-plus-msix-<version>`, attached to each tagged release). The Store signs it for free, so Store installs show no SmartScreen warning. The MSI stays as it is.

## Checklist (English)

Partner Center: <https://partner.microsoft.com/dashboard> (free registration for individuals and companies).

1. **Reserve the names.** Apps and games › **New product** › **MSIX or PWA app** › name **Yajes Plus** › Reserve. Then in the new app: **Product management › Manage app names** (or *App management*) › reserve **ياجس بلس** too (the Arabic name the package shows on Arabic Windows).
2. **Copy the identity.** In the app: **Product management › Product identity**. Copy these into GitHub › repo **Settings › Secrets and variables › Actions › Variables** (variables, not secrets: they are public anyway):
   - `Package/Identity/Name` → variable **STORE_IDENTITY_NAME**
   - `Package/Identity/Publisher` (starts with `CN=`) → variable **STORE_PUBLISHER**
   - `Package/Properties/PublisherDisplayName` → variable **STORE_PUBLISHER_DISPLAY_NAME**
   - **Store ID** (12 characters, starts with `9`) → secret **STORE_APP_ID**
3. **Make the next build.** Re-run the "Build Yajes Plus" workflow (or push the next tag). The `.msixupload` now carries your real identity.
4. **First submission, by hand** (the Store API can only update an app that already has one): **Start your submission** › Pricing: *Free* · Properties: category *Business* · Age ratings: fill the questionnaire · Packages: upload `YajesPlus-<version>.msixupload` · Store listings: English and Arabic (text below) · **Submission options › Notes for certification**: paste the note below **and a working test activation key** (reviewers must get past the activation screen) · Restricted capabilities: paste the justification below · **Submit**.
5. **API access for automatic submissions.** Gear icon › **Account settings › User management › Microsoft Entra applications** › **Create Microsoft Entra application** (associate/create a tenant first if asked) › role **Manager** › open it › **Add new key**. Copy **Tenant ID**, **Client ID** and the **Key** (shown only once). Then **Account settings › Legal info › Developer** › copy **Seller ID**.
6. **The 5 values for Hark / GitHub secrets** (repo Settings › Secrets and variables › Actions › **Secrets**; add them yourself, or give them to Hark through its secure form, never in a chat message):

   | Secret | Where it is |
   |---|---|
   | `PARTNER_CENTER_TENANT_ID` | Entra application page (step 5) |
   | `PARTNER_CENTER_CLIENT_ID` | Entra application page (step 5) |
   | `PARTNER_CENTER_CLIENT_SECRET` | the Key from "Add new key" (step 5) |
   | `PARTNER_CENTER_SELLER_ID` | Account settings › Legal info › Developer |
   | `STORE_APP_ID` | Product identity › Store ID (step 2) |

   From then on each non-pre-release tag `v*` sends its package to certification by itself (job **store**). By hand: Actions › **Submit to Microsoft Store** › Run workflow (version, and "commit" off = draft only). Without the secrets the job just writes a notice; it never fails a release.

## قائمة الخطوات (العربية)

مركز الشركاء: <https://partner.microsoft.com/dashboard> (التسجيل مجاني).

1. **احجز الاسم.** Apps and games › **New product** › **MSIX or PWA app** › الاسم **Yajes Plus** › Reserve. ثم داخل التطبيق: **Product management › Manage app names** واحجز أيضًا **ياجس بلس** (الاسم الذي يظهر في ويندوز العربي).
2. **انسخ قيم الهوية.** داخل التطبيق: **Product management › Product identity**، وضعها في GitHub › **Settings › Secrets and variables › Actions › Variables**:
   - `Package/Identity/Name` ← المتغير **STORE_IDENTITY_NAME**
   - `Package/Identity/Publisher` (يبدأ بـ `CN=`) ← المتغير **STORE_PUBLISHER**
   - `Package/Properties/PublisherDisplayName` ← المتغير **STORE_PUBLISHER_DISPLAY_NAME**
   - **Store ID** (12 حرفًا يبدأ بـ 9) ← السر **STORE_APP_ID**
3. **أعد تشغيل البناء** (Build Yajes Plus) أو أصدر الوسم التالي؛ الحزمة `.msixupload` ستحمل هويتك الحقيقية.
4. **أول إرسال يدويًا:** **Start your submission** › السعر: *مجاني* · الفئة: *Business* · تقييم العمر: أجب الاستبيان · Packages: ارفع `YajesPlus-<الإصدار>.msixupload` · صفحات المتجر بالإنجليزية والعربية (النص بالأسفل) · **Notes for certification**: الصق الملاحظة بالأسفل **ومعها مفتاح تفعيل تجريبي يعمل** (المراجع يجب أن يتجاوز شاشة التفعيل) · Restricted capabilities: الصق التبرير بالأسفل · **Submit**.
5. **صلاحية الإرسال التلقائي:** أيقونة الترس › **Account settings › User management › Microsoft Entra applications** › **Create Microsoft Entra application** › الدور **Manager** › افتحه › **Add new key**. انسخ **Tenant ID** و**Client ID** و**Key** (يظهر مرة واحدة فقط). ثم **Account settings › Legal info › Developer** وانسخ **Seller ID**.
6. **القيم الخمس لياجس/أسرار GitHub** (Settings › Secrets and variables › Actions › **Secrets**؛ أضفها بنفسك أو أعطها لـ Hark عبر النموذج الآمن، وليس في رسالة محادثة): `PARTNER_CENTER_TENANT_ID` و`PARTNER_CENTER_CLIENT_ID` و`PARTNER_CENTER_CLIENT_SECRET` و`PARTNER_CENTER_SELLER_ID` و`STORE_APP_ID`. بعدها كل وسم `v*` غير تجريبي يُرسل تلقائيًا للمراجعة. بدون الأسرار تكتب المهمة ملاحظة فقط ولا تُفشل الإصدار.

## Store listing text

**Privacy policy URL:** English <https://plus.yaajes.com/en/privacy/> · Arabic <https://plus.yaajes.com/privacy/> (both checked, online). **Website:** <https://plus.yaajes.com/> · **Support:** help@yaajes.com · **Terms:** <https://plus.yaajes.com/en/terms/>

### English

**Short description:** Customer messaging, contacts and Google Maps leads for small businesses, on your own PC.

**Description:**
Yajes Plus helps small businesses keep in touch with their own customers from a Windows PC. Import your contact lists, clean and de-duplicate phone numbers, find local businesses on Google Maps, and send personalised messages through WhatsApp Web with safe pacing, daily limits and opt-out handling. Everything is stored on your PC; Yajes Plus has no server and does not collect your data.

Yajes Plus needs an activation key from Yajes (yaajes.com). It is an independent product and is not affiliated with, endorsed or sponsored by WhatsApp, Meta or Google. Use it only to message people who agreed to hear from you, and follow WhatsApp's terms.

**Features:**
- Contacts: import Excel/CSV, Arabic digits and all common phone formats, duplicate and opt-out handling
- Google Maps leads: search by place and keyword, import results into your contacts without duplicates
- Campaigns: personalised messages, attachments, scheduling, pause/resume, crash-safe queue
- Safety: send pacing, daily caps, cooldowns and warm-up for new numbers
- Auto-reply rules and an inbox for replies
- Optional Google connection: Contacts, Calendar reminders, export to Google Sheets
- Full Arabic and English interface

### العربية

**وصف مختصر:** مراسلة العملاء وإدارة جهات الاتصال وجلب العملاء المحتملين من خرائط Google للأعمال الصغيرة، على جهازك.

**الوصف:**
ياجس بلس يساعد الأعمال الصغيرة على التواصل مع عملائها من جهاز ويندوز. استورد قوائم جهات الاتصال، ونظّف الأرقام واحذف المكرر، وابحث عن الأنشطة التجارية المحلية في خرائط Google، وأرسل رسائل مخصّصة عبر واتساب ويب بوتيرة آمنة وحدود يومية واحترام طلبات إلغاء الاشتراك. كل البيانات محفوظة على جهازك؛ ليس لياجس بلس خادم ولا يجمع بياناتك.

يحتاج ياجس بلس إلى مفتاح تفعيل من ياجس (yaajes.com). هو منتج مستقل وغير تابع لواتساب أو Meta أو Google ولا معتمد منها. استخدمه لمراسلة من وافقوا على التواصل معك فقط، والتزم بشروط واتساب.

**المزايا:**
- جهات الاتصال: استيراد Excel/CSV، الأرقام العربية وكل صيغ الأرقام الشائعة، حذف المكرر وإلغاء الاشتراك
- عملاء خرائط Google: البحث بالمكان والكلمة واستيراد النتائج دون تكرار
- الحملات: رسائل مخصّصة، مرفقات، جدولة، إيقاف واستئناف، طابور إرسال آمن من الأعطال
- الأمان: وتيرة إرسال، حدود يومية، فترات تهدئة وتسخين للأرقام الجديدة
- قواعد الرد التلقائي وصندوق للردود
- ربط اختياري بـ Google: جهات الاتصال، تذكيرات التقويم، التصدير إلى Google Sheets
- واجهة عربية وإنجليزية كاملة

### Notes for certification (paste in Submission options)

> Yajes Plus is a Win32 desktop app (.NET Framework 4.8, WebView2) packaged as MSIX. Test activation key: **<owner adds a working key here>**. WhatsApp features need a WhatsApp account scanned with a phone (QR code), so they may not be testable; contacts import, Google Maps search and settings work without it. On first use of Google Maps search the app downloads its search engine (a zip from the app's own GitHub release, checked against a SHA-256 built into the app) into %LocalAppData%\YajesPlus; it is part of the described Google Maps feature, not new functionality. Updates come only from the Store (the built-in updater is off in the Store build).

### Restricted capabilities justification

> **runFullTrust:** Yajes Plus is an existing Win32 desktop application (WinForms + WebView2) packaged with the Desktop Bridge.
> **unvirtualizedResources:** the app keeps its user data, WhatsApp Web sessions, its downloaded Google Maps engine and its optional "start with Windows" entry in the real %LocalAppData%\YajesPlus and HKCU Run key, shared with the same app installed by MSI, so customers moving to the Store version keep their data and helper processes (msedgewebview2, the engine, ChromeDriver) see the same files. It writes nothing outside the user's own profile.

## Honest risks (read before submitting)

- **WhatsApp automation is the biggest risk.** WhatsApp's terms forbid bulk/automated messaging and unofficial clients, and Meta files trademark/IP complaints against such tools. Microsoft can reject the app or remove it later under its policies on accurate representation (10.1), intellectual property and spam/abusive content. Keep the listing about messaging *your own customers*, never say "bulk", "spam" or "unlimited", do not use the WhatsApp logo or green branding in screenshots, and keep the "not affiliated" line. Even then approval is not guaranteed, and a removal can happen after approval.
- **Downloaded code (policy 10.2).** The app downloads the Google Maps engine and ChromeDriver at runtime. That is allowed when it is part of the described feature and verified, but reviewers can question it; the certification note above explains it.
- **Google Maps scraping.** Google's terms restrict automated collection from Maps. Google could complain; Microsoft may act on it.
- **Activation key.** Without a working test key in the certification notes the app will be rejected (reviewers cannot use it). The listing must say a key is needed (it does). Selling keys outside the Store is allowed for non-game apps, but the price must not be hidden.
- **Restricted capabilities.** `runFullTrust` is routine. `unvirtualizedResources` needs the justification above and may be questioned; if Microsoft refuses it, the fallback is a build without it (data then lives in a private per-package folder and is deleted on uninstall); ask Hark to make that build.
- **Store vs MSI on one PC.** Both can be installed side by side and share the same data folder; uninstalling either keeps the data. Customers should use one of them.

## How it works (for maintainers)

- `Installer/msix/Package.appxmanifest`: x86, full trust, Windows 10 1809+, English/Arabic name from `Strings/*/Resources.resw`, execution alias `YajesPlus.exe`, write virtualization off. Logos: `Installer/msix/Assets`, made from `app.ico` by `python tools/msix/make-logos.py`.
- `Installer/msix/make-msix.ps1`: build output → `YajesPlus-<v>.msix` (unsigned) + `.msixupload`; `-TestSign` adds a copy signed with a throwaway self-signed certificate for install tests only.
- `Installer/msix/test-msix.ps1` (CI): trusts the test certificate, Add-AppxPackage, starts through the alias from System32, checks the first screen, package identity, real %LocalAppData% data, no writes to the install folder, Google Maps engine install from the package, uninstall keeps data.
- In the app, `PackageIdentity` (GetCurrentPackageFullName): the Store build never reads update.json or runs an MSI (Settings › About says "Installed from the Microsoft Store…"), and the Windows sign-in entry and the daily Google Maps task point at the alias `%LocalAppData%\Microsoft\WindowsApps\YajesPlus.exe`, not the versioned WindowsApps folder.
- Version: the package version is the app version + `.0` (Store rule).

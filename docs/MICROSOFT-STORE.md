# Yajes Plus in the Microsoft Store

**What goes to the Store is the Store edition**: the same source built with `-p:StoreEdition=true` (compile-time constant `STORE_EDITION`, `YajesPlus/Store/Edition.cs`), packaged only as `YajesPlus-Store-<version>.msixupload` (CI job `store-edition`, artifact `yajes-plus-store-<version>`, attached to each tagged release). It is built to pass certification: no code downloaded at run time, no WhatsApp Web automation, consent and opt-out built in, and it works without an activation key. The MSI and ZIP are unchanged.

The full app's MSIX (`YajesPlus-<version>.msixupload`, artifact `yajes-plus-msix-<version>`) is still built and install-tested in the MSI job, but only as a sideload/test package. It is no longer attached to releases and must not be submitted: it carries everything the Store would reject (see "Why not the full app" at the end).

## Store edition: what is in and what is out

| Feature | MSI / ZIP (full app) | Store edition |
|---|---|---|
| Sending through WhatsApp Web inside the app (injected wa-js / FMARK scripts, auto-click, multi-account rotation, warm-up) | yes | **no**: WhatsApp Web is never loaded (`MainUC.InitBrowser` returns), the page scripts (`wa\*.js`, `wapi.js`, `chatTemplate.csv`) are not in the package |
| **Assisted send**: the app opens each person's chat with WhatsApp's own click-to-chat link (`whatsapp://send` in WhatsApp for Windows, or `wa.me` in the browser) with the message typed in; the user presses Send, then "Sent, next" | no | **yes** |
| **WhatsApp Business Cloud API** (official, Meta Graph API) with the user's own Phone number ID + access token (DPAPI-encrypted on the PC), text messages and approved template messages with variables, lists the account's templates | no | **yes** (delivery status: Meta only reports it by webhook, which a desktop app cannot receive; the app shows "accepted by Meta" with the message id, never "delivered") |
| Contacts, saved lists, smart lists, import from Excel/CSV/vCard, paste numbers, saved message templates | yes | yes (same data and commands) |
| **Consent**: per contact "agreed to hear from me" with its source (booking form, in the shop…); sends go only to people marked as agreed, or the sender ticks "I confirm these people agreed" (recorded as their consent) | no | **yes** |
| **Opt-out**: opt-out list always honoured (consent book + block list + contacts store), "Asked to stop" button during assisted send, opt-out line added to each text message (Arabic or English by the message's language, or the user's own line) | block list only | **yes** |
| Scheduled sends | WhatsApp Web campaign schedules (vendor schedule table, ScheduleChecker) | reminders: the app reminds at the time while open; a Cloud API send can start by itself |
| Auto-reply bot, AI replies, inbox | yes (WhatsApp Web) | **no** (needs WhatsApp Web injection; Cloud API replies need a webhook server) |
| Google Maps leads search, Maps power tools, daily Maps refresh, Maps engine download | yes | **no** (engine never downloaded; `--maps-*` command lines refused; the build has no engine info) |
| ChromeDriver download / Selenium tools, Group Finder, Social Finder, group tools, number checker, link checker | yes | **no** (`ChromeDriverProvisioner` throws; every tool route refused) |
| Google account (Contacts, Calendar, Sheets) | yes | not in the Store edition (smaller review surface) |
| Activation | key required, after a **free 3-day trial on every device** (1.0.30: every feature, no key, no sign-up) | **free 3-day trial on every device with no daily cap** (1.0.30), then **sending is locked** (1.0.32: every send path; "Your free trial has ended" screen with plus.yaajes.com and help@yaajes.com) until an activation key from the developer is entered; contacts, templates, history and backup stay viewable. No shop link and no price in the app |
| Updates | in-app updater (MSI) | Microsoft Store only |
| Start with Windows, tray | yes | no sign-in entry |
| Data folder | `%LocalAppData%\YajesPlus` | package-private `%LocalAppData%\Packages\<family name>\LocalState\YajesPlus` (removed with the app); manifest has **no** `unvirtualizedResources` |
| Interface | full workspace (`index.html`) | Store page (`store.html`), Arabic first, right to left, English switch |
| Website & support (الموقع والدعم) | links in the full workspace as before | small button on Home, a card on the **Help** page and in **Settings** › About: "Open the website" opens <https://plus.yaajes.com/> in the default browser, "Email us" opens a mail to help@yaajes.com (`store.open-link`, rules in `StoreLogic.ExternalLink`). Neutral wording only: no QR, WhatsApp Web, "unofficial", Google Maps or "full version / more features outside the Store" anywhere in the Store edition (checked by `tools/tests/store-edition` and `store-check.py`) |

How it is enforced, so a reviewer cannot reach anything that is out:
- **Bridge gate** (`YajesForm.ExecuteWebCommand`): in the Store edition only `store.*` commands and a short allow list (`StoreAllowedCommands` in `YajesForm.StoreEdition.cs`: language, window buttons, numbers parse/file, templates, block list, contact edit/export, `updates.check`) run; everything else is refused before it starts.
- **Entry points shut at the source**: `MainUC.InitBrowser` (WhatsApp Web), `ChromeDriverProvisioner.EnsureDriverFolder`, `MapsEngineSetup.EnsureReady/CanDownload`, `Program.Main` (`--maps-*` refused before anything else), `InitializeWebShell` (no WhatsApp auto-connect), `OpenToolById`, `StartBackgroundServices` (no inbox, auto-reply or broadcast engine), the WhatsApp Web campaign schedules, the HKCU Run key.
- **Files left out** of the Store build (`YajesPlus.csproj`, `StoreEdition` conditions): `wa\wppconnect-wa.js`, `wa\wa-bridge.js`, `wa\wa-probe.js`, `wapi.js`, `chatTemplate.csv`, `ScheduleChecker.exe`, `WaSender.exe`; no Maps engine info is compiled in. The vendor DLLs (WPPHelper and others) still ship because the code references them; nothing in the Store edition calls into their WhatsApp Web paths.
- **Words left out of the Store binary** (1.0.34): every line of the shared source that names WhatsApp Web, wa-js / WPP, "scan the QR code", bulk or unlimited sending has an `#if STORE_EDITION` neutral twin (the MSI compiles the original in `#else`), the WPPHelper stand-in is `WASender.WaPageHelper` behind a `global using WPPHelper` alias, and the Store edition ships its own trimmed language tables `Installer/store/languages/*.json` (`python tools/store/gen-store-languages.py`; CI checks they are current). The source scan in `tools/tests/store-edition`, the output check in the `store-edition` job and `Installer/msix/test-store-msix.ps1` fail on any of these words in YajesPlus.exe or the language tables.
- **Tests**: `tools/tests/store-edition` (pure rules + a source scan that every gate above is in place and that the allow list holds no WhatsApp Web / Maps / group / Google command), `tools/webui-check/store-check.py` (every Store screen in Arabic and English: no errors, no raw keys, RTL, no sideways scroll, only allowed commands, no "bulk"/"spam"/"unlimited"), `Installer/msix/test-store-msix.ps1` (installed package on a clean runner: opens without a key straight to the Store page in Arabic RTL, no automation files in the package, no driver/engine process or download, no WhatsApp Web profile, the Maps command refused, package-private data, nothing written to the install folder or the real `%LocalAppData%\YajesPlus`, uninstall removes it).

## Checklist for the owner (English)

Partner Center: <https://partner.microsoft.com/dashboard> (free registration for individuals and companies).

1. **Reserve the names.** Apps and games › **New product** › **MSIX or PWA app** › name **Yajes Plus** › Reserve. Then **Product management › Manage app names**: reserve **ياجس بلس** too. (This is the Store edition's product. If you already reserved "Yajes Plus" for the earlier full-app package, use that same product: nothing was ever submitted to it.)
2. **Copy the identity** (Product management › Product identity) into GitHub › repo **Settings › Secrets and variables › Actions › Variables**:
   - `Package/Identity/Name` → **STORE_EDITION_IDENTITY_NAME**
   - `Package/Identity/Publisher` (starts with `CN=`) → **STORE_EDITION_PUBLISHER**
   - `Package/Properties/PublisherDisplayName` → **STORE_EDITION_PUBLISHER_DISPLAY_NAME**
   - **Store ID** (12 characters, starts with `9`) → secret **STORE_EDITION_APP_ID** (the older secret name `STORE_APP_ID` also works)
3. **Make the next build** (re-run "Build Yajes Plus" on `release/1.0.0`, or push the next tag). `YajesPlus-Store-<version>.msixupload` then carries the real identity (until then CI uses a local test identity that installs but that the Store would reject).
4. **First submission, by hand**: Start your submission › **Pricing**: Free · **Properties**: category *Business* (subcategory none or *Customer relationship*), privacy policy URL <https://plus.yaajes.com/en/privacy/>, "This product accesses, collects or transmits personal information": **Yes** (contacts the user types or imports stay on the PC; messages go to WhatsApp/Meta when the user sends) · **Age ratings**: questionnaire (communication between users: yes, it opens WhatsApp chats; no user-generated content shared by the app) · **Packages**: upload `YajesPlus-Store-<version>.msixupload` from the release · **Store listings**: English and Arabic, text in `docs/store/LISTING.md`; screenshots of the Store page (Home, New message, Current send, Contacts & consent, Settings), **no WhatsApp logo, no green WhatsApp-style colours** · **Submission options › Notes for certification**: paste the reviewer note from `docs/store/REVIEWER-NOTES.md` · **Restricted capabilities**: paste the `runFullTrust` justification from the same file · Submit.
5. **API access for later automatic submissions** (unchanged): gear › Account settings › User management › **Microsoft Entra applications** › create one with role **Manager** › Add new key; copy Tenant ID, Client ID, Key; Account settings › Legal info › Developer › Seller ID. GitHub **Secrets**: `PARTNER_CENTER_TENANT_ID`, `PARTNER_CENTER_CLIENT_ID`, `PARTNER_CENTER_CLIENT_SECRET`, `PARTNER_CENTER_SELLER_ID`, plus `STORE_EDITION_APP_ID` from step 2. From then on every non-pre-release tag `v*` sends `YajesPlus-Store-<version>.msixupload` to certification (job **store**, workflow `store-submit.yml`); without the secrets the job writes a notice and never fails a release.
6. **Activation key and price**: every device gets a free 3-day trial with no daily cap (1.0.30, `TrialLogic` / `TrialClock`); after it sending is locked until an activation key from the developer is entered (owner, 27 Dec 2026: no free use after the trial; people get a key by contacting us via https://plus.yaajes.com/ or help@yaajes.com). The app shows no price and no shop link. Reviewers get the full 3-day trial, so no key needs to be given to them.

## قائمة الخطوات للمالك (العربية)

مركز الشركاء: <https://partner.microsoft.com/dashboard> (التسجيل مجاني).

1. **احجز الاسم:** Apps and games › **New product** › **MSIX or PWA app** › الاسم **Yajes Plus** › Reserve، ثم **Product management › Manage app names** واحجز **ياجس بلس**. (إن كنت حجزت الاسم سابقًا لحزمة النسخة الكاملة فاستخدم نفس المنتج؛ لم يُرسل له شيء.)
2. **انسخ الهوية** من Product management › Product identity إلى GitHub › Settings › Secrets and variables › Actions › **Variables**:
   `Package/Identity/Name` ← **STORE_EDITION_IDENTITY_NAME** · `Package/Identity/Publisher` (يبدأ بـ CN=) ← **STORE_EDITION_PUBLISHER** · `Package/Properties/PublisherDisplayName` ← **STORE_EDITION_PUBLISHER_DISPLAY_NAME** · و**Store ID** (12 حرفًا يبدأ بـ 9) ← السر **STORE_EDITION_APP_ID**.
3. **أعد تشغيل البناء** أو أصدر الوسم التالي، فتحمل الحزمة `YajesPlus-Store-<الإصدار>.msixupload` هويتك الحقيقية.
4. **أول إرسال يدويًا:** السعر مجاني · الفئة Business · رابط سياسة الخصوصية https://plus.yaajes.com/privacy/ · "يجمع بيانات شخصية": نعم (جهات الاتصال تبقى على الجهاز) · استبيان العمر · ارفع `YajesPlus-Store-<الإصدار>.msixupload` · صفحات المتجر بالعربية والإنجليزية (النص في docs/store/LISTING.md) مع لقطات من شاشات النسخة (بدون شعار واتساب وبدون اللون الأخضر) · **Notes for certification**: الصق ملاحظة المراجع من docs/store/REVIEWER-NOTES.md · **Restricted capabilities**: الصق تبرير `runFullTrust` من نفس الملف · Submit.
5. **الإرسال التلقائي لاحقًا:** أنشئ تطبيق Microsoft Entra بدور Manager وأضف الأسرار `PARTNER_CENTER_TENANT_ID` و`PARTNER_CENTER_CLIENT_ID` و`PARTNER_CENTER_CLIENT_SECRET` و`PARTNER_CENTER_SELLER_ID` و`STORE_EDITION_APP_ID` (بنفسك أو عبر النموذج الآمن في Hark، وليس في رسالة محادثة).
6. **مفتاح التفعيل:** كل جهاز يحصل على تجربة مجانية لمدة 3 أيام بدون حد يومي (1.0.30)، وبعدها يتوقف الإرسال حتى يُدخل المستخدم مفتاح تفعيل يحصل عليه منا (التواصل عبر https://plus.yaajes.com/ أو help@yaajes.com)، وتبقى جهات الاتصال والقوالب والسجل والنسخ الاحتياطي متاحة. لا يظهر في التطبيق سعر ولا رابط متجر. المراجع يحصل على التجربة الكاملة لمدة 3 أيام، فلا يلزم إعطاؤه مفتاحًا.

## Store listing text, reviewer notes, runFullTrust justification

- Listing text (English + Arabic, short description, description, features, search terms, wording rules): [`docs/store/LISTING.md`](store/LISTING.md)
- Notes for certification and the `runFullTrust` justification (paste in Submission options): [`docs/store/REVIEWER-NOTES.md`](store/REVIEWER-NOTES.md)
- Privacy policy URL: <https://plus.yaajes.com/en/privacy/> (English) · <https://plus.yaajes.com/privacy/> (Arabic). Website: <https://plus.yaajes.com/> · Support: help@yaajes.com

## Remaining certification risks (honest)

- **WhatsApp as a brand and as a channel.** Even without automation, a messaging tool around WhatsApp can be questioned under policies 10.1 (accurate representation) and 11.x (IP: trademarks). Mitigations in place: the listing is about messaging *your own customers who agreed*, the name/logo are ours, "WhatsApp" is used only to say what it connects to, the "not affiliated" line is in the listing and in the app, no WhatsApp logo or green branding. Do not add screenshots of WhatsApp itself. Meta could still file a trademark complaint; Microsoft would then ask for changes.
- **Assisted send is still "sending to many people".** It is one chat at a time and the user presses Send, which is what WhatsApp's click-to-chat link is for, but a reviewer may still read it as a mass-messaging tool. The consent screen, opt-out line and daily free limit are there to show the opposite; keep screenshots on consent and opt-out.
- **Cloud API mode needs a Meta account**, so reviewers cannot test it end to end. The note says so; assisted send is fully testable.
- **Delivery status in Cloud API mode** is "accepted by Meta" only (no webhook). The app never claims "delivered".
- **Opt-out replies are not read automatically** (that would need WhatsApp Web automation or a webhook server). The user marks "Asked to stop" during assisted send or adds numbers to the opt-out list. The listing does not promise automatic opt-out handling.
- **Activation key sold outside the Store** is allowed for non-game apps (10.8.2), but the listing must keep saying a key removes the limit, and the price must be visible on the website.
- **Vendor DLLs** (WPPHelper.dll and others) still ship inside the package because the code references them, even though no Store-edition path calls them. A static scan could notice WhatsApp Web script strings in them. Removing them needs the full app's code to be split so the Store build does not compile those parts (larger refactor).
- **Package-private data**: uninstalling the Store edition deletes its data (contacts, consent records). The app has no backup/export of the consent book yet; contacts can be exported (CSV) from the full app.
- **Reminders only fire while the app is open** (no Windows sign-in entry in the Store edition).
- **Untested on a real PC**: CI installs and starts the package and checks the gates, but has no WhatsApp and no Meta account. Before the first submission, run on a real PC: assisted send to two of your own numbers with WhatsApp for Windows and with wa.me, the opt-out line, "Asked to stop", a Cloud API test number from Meta (text within 24 h and the `hello_world` template), the free limit (26th message refused), and a key unlocking it.

## Why not the full app (kept for reference)

The full app's MSIX (artifact only) automates WhatsApp Web by injecting scripts (WhatsApp's terms forbid unofficial automated clients), downloads the Google Maps engine and ChromeDriver at run time (policy 10.2 scrutiny), scrapes Google Maps (Google's terms), needs `unvirtualizedResources`, and requires a purchased key before anything works. Each of these is a likely rejection or later removal; the Store edition removes all of them.

## How it works (for maintainers)

- **Build:** `dotnet build YajesPlus.csproj -c Release -p:StoreEdition=true` (no Maps engine fetch). `YajesPlus.csproj` defines `STORE_EDITION`, leaves out the WhatsApp Web files and adds `store.html/js/css` to the output (the MSI output keeps exactly its old file set).
- **Code:** `YajesPlus/Store/Edition.cs` (the constant), `Store/StoreLogic.cs` (pure rules: consent plan, opt-out line, click-to-chat links, free allowance, Cloud API payloads and error texts), `Store/StoreData.cs` (`SysFiles\store-edition.json` settings, current send, history, reminders, usage; `SysFiles\store-consent.json` consent book; DPAPI token; `CloudApiClient`), `YajesForm.StoreEdition.cs` (bridge commands `store.*`, the allow list, assisted send, the Cloud API run, reminders, activation dialog), `WebUI/store.*` (the page, AR + EN strings inside `store.js`).
- **Package:** `Installer/msix/make-msix.ps1 -Manifest Package.store.appxmanifest -Strings Strings-store -FileName YajesPlus-Store` (defaults unchanged for the full app's package). Data: `AppPaths.LocalRoot` is `%LocalAppData%\Packages\<family>\LocalState\YajesPlus` when the Store edition runs packaged.
- **CI:** job `store-edition` in `build-msi.yml` (tests, page check, build, package, `test-store-msix.ps1`, artifacts `yajes-plus-store-<version>` and `store-edition-test-logs`); the release job attaches `YajesPlus-Store-<version>.msixupload`; `store-submit.yml` submits it.
- **Version:** package version = app version + `.0`.

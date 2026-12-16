# Yajes Plus - release status

## 1.0.6 (current)
- Download: https://github.com/samie3/YajesPlus-/releases/latest
- Assets: `YajesPlus-1.0.6.msi`, `YajesPlus-1.0.6.zip`, `SHA256SUMS.txt`, `update.json`
- MSI size: `154,583,040` bytes
- ZIP size: `180,690,473` bytes
- SHA-256:
  - `AC6A0D628A81D7974029394DC16125A35322D42B46D5EE3102B61E5D7D346D44  YajesPlus-1.0.6.msi`
  - `667952414C0F7DE4D7F294A6D46E2C02D87AD5D09C1D07BDF0922ED8C0D01E84  YajesPlus-1.0.6.zip`
- What changed: the startup splash is shown before data-folder preparation and the preparation now runs in parallel with the license check (splash visible at ~0.8 s); boot recovery escalates from one web view reload to a full WebView recreation if the interface still does not start.
- Verification: Release build 0 errors; startup trace reviewed; activation window smoke test after the flow change; MSI upgrade over 1.0.5 exit 0 with matching executable hash and a working installed app. See "1.0.6 checks" below.

## 1.0.5
- Download: https://github.com/samie3/YajesPlus-/releases/latest
- Assets: `YajesPlus-1.0.5.msi`, `YajesPlus-1.0.5.zip`, `SHA256SUMS.txt`, `update.json`
- MSI size: `154,619,904` bytes
- ZIP size: `180,690,296` bytes
- SHA-256:
  - `F4786AB202D6C7AA4EA939684E3B464D123C1953A8257324B493864AC57C43DD  YajesPlus-1.0.5.msi`
  - `74BF1AE7A834D0BC3060B29D112D1C343EF347640C6773BB71424FD832B08B15  YajesPlus-1.0.5.zip`
- What changed: the legacy activation form was replaced by a modern WebView2 activation window (English and Arabic with RTL, 4x4 license key entry with paste support, dark theme, support links to yaajes.com, help@yaajes.com and WhatsApp activation); a visible lightweight startup splash now appears while the app starts; the license check starts in parallel with data-folder preparation (startup trace ~7 s to a loaded workspace); the boot handshake is hardened with a WebShell watchdog and a WebUI retry screen instead of an endless "Preparing your workspace" state.
- Verification: Release build 0 errors; activation window checked in English and Arabic in light and dark themes over the WebView2 DevTools protocol; invalid-key error round-trip; language switch persisted; MSI upgrade over 1.0.4 exit 0 with matching executable hash and working shortcuts. See "1.0.5 checks" below.

## 1.0.4
- Download: https://github.com/samie3/YajesPlus-/releases/latest
- Assets: `YajesPlus-1.0.4.msi`, `YajesPlus-1.0.4.zip`, `SHA256SUMS.txt`, `update.json`
- MSI size: `154,574,848` bytes
- ZIP size: `180,678,791` bytes
- SHA-256:
  - `0B84F4E2823A4A0E8772F65F8F482C208F5A6222643A5AEAEE8636AAE40B2147  YajesPlus-1.0.4.msi`
  - `F2A08D1120CED025FA5F71946162CA8911C05D9E0FBE18EBDF53334227B10FBE  YajesPlus-1.0.4.zip`
- What changed: internal project renamed from the legacy name to `YajesPlus`; repository is self-contained (runtime templates moved under `assets\`); installer defaults use repo-relative paths; in-app updater defaults to the latest GitHub `update.json`.
- Application behavior is unchanged from verified 1.0.3.
- Verification: Release build 0 errors, clean-clone (tracked files only) build 0 errors, installed-app launch and update manifest check verified. See "1.0.4 checks" below.

## 1.0.3
- Highlights: 36,756-contact load 100 s -> 2.6 s; inbox poll 568 ms; per-account WebView2 isolation fixed (Add account opens a real new QR); AI Reply reduced to one API key with automatic provider/model detection; recent chats fixed; jargon removed; exports no longer block on save dialogs.
- Verified end-to-end in the running app: every UI route in English and Arabic, all 27 tool pages, EN/AR dictionary parity, live WhatsApp checks, DPAPI key storage, updater hash rejection and installer byte-identity.
- Artifacts: `YajesPlus-1.0.3.msi` (154,578,944 bytes, SHA-256 `8BA0C9F9B416B9737370E009850B295862DE88615C479632A05C28C1204B7878`), `YajesPlus-1.0.3.zip` (180,677,909 bytes, SHA-256 `66200508691DC8664769D1472A017D80BB760BDEE82E6A9B83D5613D472D4D09`).

## 1.0.1
- Artifacts: `YajesPlus-1.0.1.msi` (342,824,889 bytes, SHA-256 `4605801292322DB470286A871EDA5DEB38E2DEDCB22F4BC5A548003771DBE3E5`), `YajesPlus-1.0.1.zip` (405,464,728 bytes, SHA-256 `1933527D4505A0DF7284C89348CEF580454A27B02EBDC8E4E44CE1C9D99467D7`).
- Upgrade 1.0.0 -> 1.0.1 exit 0; uninstall exit 0; reinstall exit 0. `maps.db`, both profiles and the WebView profile survived. The installed app reports 1.0.1 in Settings.
- Direct paste import on Contacts and Google Contacts File (one number per line, optional name, `+`/`00` normalization, dedupe, invalid-row counts): 8/8.
- Get Group Members rebuilt as an in-frame WebView page with connection status, group/community picker, extraction, dedupe and Excel export. Live 12/12: 88 groups loaded, 1,024 unique members extracted, Excel saved, Arabic RTL.
- Leaving the embedded WhatsApp browser parks it instead of closing it; the dashboard stays connected, the WebView survives and reopens the same instance: 6/6.
- Regression: full UI 32/32, tools 21/21, Contacts CSV 24/24.

## License (fixed and verified)
- Activation and verification are handled by the configured license server (`activate_license`, `verify_license`).
- Activation with a key typed into the app opens the main window and writes the license file; startup with a saved license opens the main window through the verify path.
- A license is accepted only when the server reports `status:true` AND the vendor validator returns a non-null value. Missing files, server errors and rejections are invalid.
- Startup license wait is 15 s (the check runs in parallel with data-folder preparation); public-IP lookup has a 3 s timeout and is cached per process.

## Verified in the installed app (1.0.3 baseline)
- Main window, Tools page (navy), Get Group Member, Groups Joiner (1000x560, no clipping), embedded browser (WhatsApp Web login page loads, no WebView2 loader error, no NullReference), Settings (General tab with Language: English/Arabic), Connected WhatsApp accounts dialog.
- No crash log.

## Functional pass
- Build: `dotnet build YajesPlus.csproj -c Release` -> 0 errors (legacy warning baseline).
- All Tools cards open with no crash log and no error text.
- Contacts: export/import templates verified; empty file shows "No phone numbers found in this file."
- Campaigns: group template import verified; start with no message shows "Please enter a message first."
- Settings (language, tabs, save), Accounts and Tools layout verified.

Fixed in early passes:
- WhatsApp Warmer read `dataset.txt` from the current directory; now read from the app folder and shipped with the app.
- Startup sets the working directory to the app folder, so relative template paths resolve.
- Crash log moved to `%LOCALAPPDATA%\YajesPlus\yajesplus_crash.log`.
- WebView2 user data folder points to `%LOCALAPPDATA%\YajesPlus\WebView2`.
- Data folder migration points to `%PROGRAMDATA%\YajesPlus`; the MSI does not modify user data under ProgramData, so data survives install, upgrade and uninstall.
- Shipped `chatTemplate.csv` and `ScheduleChecker.exe` (+ config); the scheduler starts `ScheduleChecker.exe` from the app folder.
- Empty-file import alerts for contacts and groups; start-campaign validation text fixed.

## UI and robustness pass
- Tools open inside the main window (`UI\ToolHost.cs`) with a Back header; each tool is clamped to its designed size and centered.
- Alerts and errors are in-app toasts (`UI\ToastHost.cs`); in-app confirmation cards replace modal questions; loading uses a thin busy strip (`UI\ActivityBar.cs`).
- Header, back button and labels mirror correctly in Arabic RTL.
- Opening a tool is guarded: a failing tool shows a toast and is logged instead of crashing.
- Crash log rotates at 512 KB.
- Removed dead code and the old HTML tools path (`webBrowser11`, `body_MouseDown11`, `setLanguages`, etc.); value comparisons fixed where object-vs-string references were used.
- Settings and Accounts were embedded pages in later UI passes; the main workspace keeps the blue Yajes brand.

## Leads and Google Maps
- New Leads workspace (Google Maps): create/edit searches through the modal, live progress, consecutive runs, results table, in-frame opening from tool cards, "Add to contacts" with no duplicates, daily schedule toggle, Arabic/English. Automated UI checks: 13/13.
- Dedupe: saved-place count grows only by genuinely unseen places (verified twice: found=20, new=0, unchanged=20; and found=20, new=2, unchanged=18 with count 20 -> 22).
- Headless daily refresh: `YajesPlus.exe --maps-daily` ran a saved daily job end to end (34-38 s per run) and merged results without duplicates.
- Windows task: "YajesPlus Daily Maps" created from the app UI without admin rights (`Ready`), then removed with `--maps-schedule off`.
- Maps engine: `gosom/google-maps-scraper` 1.30.1 (MIT, SHA-256 verified) with its Playwright browser set bundled; runs offline after installation.

## 1.0.3 verification detail
- Bulk contact insert freeze fixed (36,756 contacts load in 2.6 s; session stays responsive).
- Phone normalization throttled (`PhoneRules` re-reads settings at most every 2 s).
- Inbox reply latency fixed: incoming messages dispatched directly from the WhatsApp store event; manual poll measured at 568 ms.
- Window minimize / maximize / restore / close verified against real window state.
- Multi-account isolation fixed: `WEBVIEW2_USER_DATA_FOLDER` override cleared when creating per-account environments; separate browser processes and profiles verified.
- AI Reply simplified to one API key with automatic provider/server/model detection; mock server tests 7/7.
- Recent chats sync fixed (383 rows, 87 groups, 296 phone contacts); Google Contacts Sync auto-pull returned 36,761 contacts; saved numbers merged with in/out counts; CSV, vCard 3.0 and Google 31-column CSV exports written instantly.
- UI cleanup: technical jargon removed from screens; collapsible sidebar preference persisted.

## Known gaps (not claimed as done)
- Unified inbox across all accounts: keep-alive registry and per-account inbox hook implemented and verified with one account; message routing to a second logged-in account needs a second WhatsApp account to verify.
- Per-account browser user-agent not implemented (separate profile and optional proxy are).
- Direct Google People API sync: CSV/vCard import-export only; needs OAuth credentials.
- Native WhatsApp status upload: depends on the WebView build; failures are reported, never faked.
- The bootstrap file `%LOCALAPPDATA%\WASender\datafolder.txt` is created by the vendor library and cannot be renamed without patching it.
- Telephony / AI voice calls are outside this codebase.
- Code signing not configured: binaries and updates are currently unsigned.
- Most legacy tools still use their original WinForms presentation inside the modern shell.
- WhatsApp-dependent flows (send/join/extract/warm-up/scheduler) need a logged-in session for full end-to-end verification.
- No clean-machine/second Windows profile test and no 125%/150% DPI test yet.
- `System.Text.Json` 10.0.0 carries a known advisory (NU1903); upgrade requires validating the net48 transitive set.

## 1.0.4 checks
- Release build (`dotnet build YajesPlus.csproj -c Release`): 0 errors, 103 legacy warnings (same baseline as 1.0.3).
- Clean-clone build from tracked files only (`git ls-files -co --exclude-standard` copied to a fresh folder): 0 errors; runtime assets (`assets\`), `lib\x86` native SQLite DLLs, `drivers\chromedriver.exe`, `WebUI\`, `languages\` all land in `bin\Release\net48`.
- MSI upgrade over installed 1.0.3: `msiexec /i YajesPlus-1.0.4.msi /qn` exit 0; installed `YajesPlus.exe` version 1.0.4.0, hash matches `bin\Release\net48\YajesPlus.exe`; Desktop shortcut `Yajes Plus.lnk` and Start Menu shortcut created; app window opened with no crash log.
- ZIP: 169 files; contains `YajesPlus.exe`, `WebUI\index.html` (v1.0.4), `languages\`, `drivers\chromedriver.exe`, `x86\SQLite.Interop.dll`, `x86\sqlite3.dll`, `gosom\`, templates and assets.
- Updater manifest: `YAJES_UPDATE_URL` / settings override still win; otherwise defaults to `https://github.com/samie3/YajesPlus-/releases/latest/download/update.json`.
- Release v1.0.4 published with MSI, ZIP, `SHA256SUMS.txt`, `update.json`; the standalone `dist/YajesPlus.exe` launcher was removed because it is not installable on its own.

## 1.0.5 checks
- Release build (`dotnet build YajesPlus.csproj -c Release`): 0 errors, 102 legacy warnings; built executable reports 1.0.5.0.
- Startup trace (`YAJES_TRACE=1`): process start to web workspace ready in ~7.0 s; visible splash at ~2.0 s; license check runs in parallel with data-folder preparation (license result at 4.7 s instead of 8.2 s sequential).
- Activation window checked over the WebView2 DevTools protocol: Arabic RTL default from the saved language, English switch updates direction and text, 16 key inputs, paste fills all groups, an invalid key returns "This license key is not valid. Check the key and try again.", close button goes through the bridge; light and dark theme screenshots reviewed.
- MSI build with WiX 5.0.2 (`wix build Installer\YajesPlus.wxs -o ..\Release\YajesPlus-1.0.5.msi -arch x86`): OK.
- MSI upgrade over installed 1.0.4: `msiexec /i YajesPlus-1.0.5.msi /qn` exit 0; installed `YajesPlus.exe` version 1.0.5.0 with the same SHA-256 as the build output (`10EB1E42...F0F9`); Desktop and Start Menu shortcuts recreated; installed app launched, responding, no crash log.
- Installed WebUI contains `activate.html`, `activate.css`, `activate.js`; sidebar version label shows `v1.0.5`.
- ZIP: 170 files; contains `YajesPlus.exe`, `WebUI\index.html` (v1.0.5), `WebUI\activate.html`, `languages\`, `drivers\chromedriver.exe`, `x86\SQLite.Interop.dll`, `x86\sqlite3.dll`, `gosom\`, templates and assets.
- `SHA256SUMS.txt` (2 lines) and `update.json` (version 1.0.5, MSI URL, lowercase hash, notes) staged in `Release\v1.0.5`.
- Updater manifest: `YAJES_UPDATE_URL` / settings override still win; otherwise defaults to `https://github.com/samie3/YajesPlus-/releases/latest/download/update.json`.
## 1.0.6 checks
- Release build (`dotnet build YajesPlus.csproj -c Release`): 0 errors, 102 legacy warnings; built executable reports 1.0.6.0.
- Startup trace (`YAJES_TRACE=1`): splash shown at 0.76 s; data-folder preparation overlapped with the license check; web workspace ready in ~8.5 s (license verify is network-bound and varies).
- Activation smoke test after moving folder preparation into the splash flow: activation page opened in Arabic RTL, then the license file was restored.
- MSI build with WiX 5.0.2 (`wix build Installer\YajesPlus.wxs -o ..\Release\YajesPlus-1.0.6.msi -arch x86`): OK.
- MSI upgrade over installed 1.0.5: `msiexec /i YajesPlus-1.0.6.msi /qn` exit 0; installed `YajesPlus.exe` version 1.0.6.0 with the same SHA-256 as the build output; installed app launched, responding, no crash log.
- ZIP: 170 files; contains `YajesPlus.exe`, `WebUI\index.html` (v1.0.6), `WebUI\activate.html`, `languages\`, `drivers\chromedriver.exe`, `x86\SQLite.Interop.dll`, `x86\sqlite3.dll`, `gosom\`, templates and assets.
- `SHA256SUMS.txt` (2 lines) and `update.json` (version 1.0.6, MSI URL, lowercase hash, notes) staged in `Release\v1.0.6`.

# Yajes Plus - release status

## 1.0.3 (current)
- MSI: `D:\autos\bot\rebrand\Release\YajesPlus-1.0.3.msi` - 154,578,944 bytes
- Zip: `D:\autos\bot\rebrand\Release\YajesPlus-1.0.3.zip` - 180,677,909 bytes
- SHA-256:
  - `8BA0C9F9B416B9737370E009850B295862DE88615C479632A05C28C1204B7878  YajesPlus-1.0.3.msi`
  - `66200508691DC8664769D1472A017D80BB760BDEE82E6A9B83D5613D472D4D09  YajesPlus-1.0.3.zip`
- Details: `Release\VERIFICATION-1.0.3.md`.
- Install hygiene: every rebuilt MSI gets a new product code, so install only the final MSI of a version (or bump the version for the next release). Duplicate 1.0.3 registrations were removed on 2026-12-10 and the installed copy now matches the shipped build byte for byte.
- Highlights: 36,756-contact load 100 s -> 2.6 s; inbox poll 568 ms; per-account WebView2 isolation fixed (Add account opens a real new QR); AI Reply reduced to one API key with automatic provider/model detection; recent chats fixed; jargon removed; exports no longer block on save dialogs.

## 1.0.1

## Artifacts (latest)
- MSI: `D:\autos\bot\rebrand\Release\YajesPlus-1.0.1.msi` - 342,824,889 bytes
- Zip: `D:\autos\bot\rebrand\Release\YajesPlus-1.0.1.zip` - 405,464,728 bytes (697 entries)
- SHA-256:
  - `4605801292322DB470286A871EDA5DEB38E2DEDCB22F4BC5A548003771DBE3E5  YajesPlus-1.0.1.msi`
  - `1933527D4505A0DF7284C89348CEF580454A27B02EBDC8E4E44CE1C9D99467D7  YajesPlus-1.0.1.zip`
- Screenshots: `D:\autos\bot\rebrand\Release\screenshots-1.0.1` (44 images) and `screenshots-1.0.1.zip`.
- Upgrade 1.0.0 -> 1.0.1 exit 0; uninstall exit 0; reinstall exit 0. `maps.db` (40,960 bytes), both profiles and the 639 MB WebView profile survived. The installed app reports 1.0.1 in Settings.

## 1.0.1 changes verified
- Direct paste import on Contacts and Google Contacts File (one number per line, optional name, `+`/`00` normalization, dedupe, invalid-row counts): 8/8.
- Get Group Members rebuilt as an in-frame WebView page with connection status, group/community picker, extraction, dedupe and Excel export. Live 12/12: 88 groups loaded, 1,024 unique members extracted, Excel saved, Arabic RTL.
- Leaving the embedded WhatsApp browser parks it instead of closing it; the dashboard stays connected, the WebView survives and reopens the same instance: 6/6.
- The native ToolHost back control is now a drawn chevron instead of the “|||” font glyph.
- Regression: full UI 32/32, tools 21/21, Contacts CSV 24/24.

## License (fixed and verified)
- Server: https://control.zaplink.net (activate_license and verify_license respond with status:true for key B4KO-9UPW-SSF8-CP45, product waoriginal, expires 2027-01-31).
- Activation with the key typed into the app: main window opens, license file written.
- Startup with the saved license: main window opens (verify_license path).
- Rule now: accepted only when the server says status:true AND the vendor validator (IPEndPointer) returns a non-null value. Missing file, server errors and rejections are invalid. Validator returns the string "None" for valid licenses in this environment; non-null is treated as accepted (same as the original code's presence check). Confirm this with the developer.
- Startup license wait is 20 s (was 2 s, too short). Public-IP lookup has a 3 s timeout (ip.dablioweb.com is currently broken: HTTPS handshake fails).

## Verified in the installed app
- Main window, Tools page (navy), Get Group Member, Groups Joiner (1000x560, no clipping), embedded browser (WhatsApp Web login page loads, no WebView2 loader error, no NullReference), Settings (General tab with Language: English/Arabic), Connected WhatsApp accounts dialog.
- No crash log.

## Open items
1. Developer: confirm validator meaning for valid licenses ("None" accepted now).
2. Developer: fix ip.dablioweb.com HTTPS (308 -> https, handshake fails).
3. Developer: delete the extra activation created by a diagnostic test: hwid "http://diagnostic.hwid" for this key.
4. Not yet tested: tool functions that need a WhatsApp login (sending, joining, extracting). Arabic switch after restart. Other tool windows.
5. Stale copies of Portuguese/Spanish exist in bin\ (not in the project any more); MSI and zip are clean.


## Functional pass (2026-12-05)

Build: `dotnet build HelloWhats.csproj -c Release` -> 0 errors, 199 warnings (same as the full-build baseline).

Verified in the running app (Out\YajesPlus, UI automation, tests in `tests\ui-smoke\`):
- All 19 Tools cards open their window with no crash log and no error text (`tools-smoke.ps1`).
- Contacts: "Download sample file" saves the template. "Import from Excel" with the template (header row only) shows "No phone numbers found in this file."
- Campaigns: "Import from Excel" loads the group template ("1 group loaded"). "Start campaign" with no message shows "Please enter a message first."
- Settings (language, tabs, save), Accounts and Tools layout were verified in the earlier UX passes.

Fixed in this pass:
- WhatsApp Warmer crashed: `dataset.txt` was read from the current directory. It is now read from the app folder, and `dataset.txt` ships with the app (copied from the original Yajes install).
- Startup now sets the working directory to the app folder, so every relative template path (`ChatListTemplate.xlsx`, `templets\`, `chatTemplate.csv`) resolves.
- Crash log moved to `%LOCALAPPDATA%\YajesPlus\yajesplus_crash.log` (it was next to the exe, which fails under Program Files).
- WebView2 user data folder points to `%LOCALAPPDATA%\YajesPlus\WebView2`.
- The app creates its `C:\ProgramData\WaSender_original\...` data folders at startup. The MSI does not install, modify or remove anything under ProgramData, so user data survives install, upgrade and uninstall (verified by static audit of the wxs and the app code).
- Shipped `chatTemplate.csv` and `ScheduleChecker.exe` (+ config) from the original install. The scheduler starts `ScheduleChecker.exe` from the app folder.
- Empty-file import alerts for contacts and groups; start-campaign validation text fixed.

Not verified here (needs a logged-in WhatsApp Web session, or a clean PC):
- Sending, joining, extracting from WhatsApp Web, scheduled runs, and warmers running against WhatsApp.
- Google Map and website extractors: the windows open, but their results were not run.
- Installing the MSI as a standard user on a clean machine (the MSI was built and administrative-extracted, not installed).

Known gaps:
- The Message editor is a MaterialSkin control and keeps its grey background.
- New labels are English-only, including in Arabic mode.
- Licence and activation code is unchanged (the owner handles licensing).

Release artifacts (`Release\`):
- `YajesPlus-1.0.0.msi` SHA256 `DA817FFF19749BDFB741D13FA819AEDD3DA8DC84235B91D902B1281DF8AD2231`
- `YajesPlus-1.0.0.zip` SHA256 `F728C0D5B40D617E71A7E05001FCEB6FEBE5741415588D8F04A414D401C0F881`



## Cleanup and in-app UI pass (2026-12-06)

Build: `dotnet build HelloWhats.csproj -c Release` -> 0 errors, 179 warnings (down from the 199 baseline).

Reversible first: full source snapshot before changes at
`C:\Users\2ww\AppData\Local\Temp\opencode\backups\YajesPlus-src-20261206-152648.zip`.

In-app UX (no more popups for normal work):
- Tools open inside the main window (`UI\ToolHost.cs`) with a Back header; the hub stays usable. Each tool is clamped to its designed size and centered instead of being stretched. Verified: all 21 tools open embedded, no crash log (`hub-test.ps1`).
- Alerts and errors are now in-app toasts (`UI\ToastHost.cs`), including toasts from tool windows. The old popup Alert is only a fallback when the main window does not exist yet.
- "Clear list" asks with an in-app Remove/Cancel card instead of a modal question. Verified: card appears, Remove clears the list (`inapp-test.ps1`).
- Validation errors ("Please enter a message first." etc.) use the toast instead of a blocking MessageBox.
- Loading popups (`Progressbar`) are shown as a thin busy strip at the bottom of the window (`UI\ActivityBar.cs`) instead of a separate window.
- Tools hub: connection status pill (click opens WhatsApp), recently used tools, search with Enter to open, debounced filtering, lighter cards.
- Header, back button and labels mirror correctly in Arabic RTL.

Error handling and robustness:
- Opening a tool is guarded: a failing tool shows a toast and is logged instead of crashing.
- A half-opened embedded form is removed and disposed.
- Toast actions and the global exception handler can no longer crash the app; the crash log rotates at 512 KB.

Cleanup (dead code removed):
- `WebScraper.cs`, `EmailMiner.cs`, `HelloWhats.Model\BaseClass.cs`, `HelpDocs\Dashboard.html` (all unreferenced).
- The old HTML tools path in `WaSenderForm.cs`: `webBrowser11`, `pictureBox1`, `browser11_DocumentCompleted`, `setEnableDesableTools`, `Body_MouseDown11`, `setLanguages`, `setPrimaryColor`, `addNewCss` (about 700 lines).
- Unused `_btnBrowser1..5` fields, unused `GetIp` class, duplicate using directives.
- 13 object-vs-string reference comparisons fixed to value comparisons (`Convert.ToString(...)`) in AddPoll, GroupLauncher, SingleLauncher, SocialMediaExtractor, GoogleCSVGenerator, GroupLinkVerify, NumberFilter and WaSenderForm.

Dependencies:
- All references resolve; the output has no conflicting assembly versions (the duplicated SQLite DLLs are the intentional x86/x64 natives).
- `System.Text.Json` 11 and `System.Resources.Extensions` 11 are available, but the net48 transitive set is pinned to the verified 10.x/8.x combination. Not upgraded without downstream validation.

Still open:
- Settings and Accounts are still modal dialogs (not embedded pages).
- Older tool code still has its own MessageBoxes and MaterialSkin styling.
- WhatsApp-dependent flows (send/join/extract/warmers/scheduler) still need a logged-in session to test.
- MSI not yet installed as a standard user on a clean machine.

Release artifacts were rebuilt from this build (see `Release\SHA256SUMS.txt`).


## Final stabilization pass (2026-12-08)

Clean build: `dotnet clean` + `dotnet build HelloWhats.csproj -c Release` -> 0 errors, 179 warnings.
Assets and drivers verified in output: WebUI, favicon, Cairo fonts, bundled ChromeDriver, System.ValueTuple.

Fixed:
- Missing System.ValueTuple 4.0.5.0 caused Selenium `Command` type-initializer failures. Added package reference, explicit lib reference and binding redirect. Standalone ChromeDriver test returned OK 158.0.8127.108.
- ChromeDriver/Chrome major mismatch. Bundled driver 158.0.8127.107 and added ChromeDriverProvisioner for future mismatches.
- WhatsApp browser WebView2 failures: removed CreateHandle-based initialization, deferred until visible, used explicit CoreWebView2Environment, and direct-hosted single-session browser without the legacy tab strip.
- Strings runtime reload did not populate `dict`; fixed. Native tools now reopen in the selected language.
- Production build no longer enables remote debugging or test-only browser launch flags.
- Added favicon, fixed focus outlines, removed stale test binaries from the output.

Verified:
- Production portable ZIP starts and opens the WhatsApp browser; UI Automation sees WhatsApp Web, `Back to tools`, and no new MainUC.Init error.
- Nine primary routes exercised in English and Arabic; screenshots include 1280x800 for all routes and 1366x768/1920x1040 for Overview, Tools and Settings.
- Contact/group import, CSV export, message save, template save, favorites, language persistence and advanced settings persistence were exercised.
- New Leads workspace (Google Maps): 13/13 automated UI checks through the WebView2 DevTools protocol (`tests\ui-smoke\leads-ui-test.mjs`). It covers search create/edit through the modal, live progress, two consecutive runs, the results table, in-frame opening from the tool cards, "Add to contacts" (0 -> 20 -> 20, no duplicates), the daily schedule toggle, and Arabic/English.
- Dedupe: the saved-place count grows only by genuinely unseen places. Verified twice: found=20, new=0, unchanged=20 with the count unchanged; and found=20, new=2, unchanged=18 with the count 20 -> 22.
- Headless daily refresh: `YajesPlus.exe --maps-daily` ran a saved daily job end to end (34-38 s per run) and merged results without duplicates.
- Windows task: "YajesPlus Daily Maps" was created from the app UI without admin rights (`Ready`), then removed with `--maps-schedule off`.
- The Maps engine is `gosom/google-maps-scraper` 1.30.1 (MIT, SHA-256 verified) with its browser set bundled. It runs offline after installation.

Open-source components integrated in this phase:
- `gosom/google-maps-scraper` 1.30.1 (MIT): Google Maps extraction engine.
- `lucian-uxui` (MIT, installed as an agent skill at `~\.agents\skills\lucian-uxui`): UI/UX element library used for design guidance.

Artifacts (final):
- `Release\YajesPlus-1.0.0.msi` - 342,804,402 bytes - SHA-256 `8A5DCFD04A812D834FA6E14A0A87C23CA126BE826CFA5F3944031C6D72368367`
- `Release\YajesPlus-1.0.0.zip` - 395,368,261 bytes - SHA-256 `CFB63463B8F5C80B839570C967089381A942BD4E9BFF65D1853FB5C9E6271308`
- MSI is per-user (`Scope="perUser"`) and installs under `%LOCALAPPDATA%\Programs\Yajes Plus`. It has 702 components and includes the bundled Maps engine.
- Final MSI install (exit 0), launch, full Leads UI test against the installed copy (13/13), and uninstall (exit 0, folder removed) were exercised as a standard user.
- Earlier in this cycle: browser smoke test, Google Maps extraction, and upgrade 1.0.1 over 1.0.0 all passed.
- All 21 tools opened and returned to the tools hub with no crash (21/21 open smoke). The two Maps cards now open the in-frame Leads page.
- Portable ZIP verified: 735 entries including WebUI, drivers, System.ValueTuple and the Maps engine.
- Resource use measured: main window in 0.1 s, 0.6 s CPU (app) and 1.2 s CPU (WebView2) over the first 10 s, 120.6 MB working set (app) and 309.8 MB for the six WebView2 processes (about 430 MB total).
- Full UI regression (`tests\ui-smoke\full-ui-regression.mjs`): 32/32 checks across all 9 routes in English and Arabic with controls exercised, zero JavaScript exceptions and zero console/log errors.
- Install -> launch -> upgrade (1.0.1 over 1.0.0) -> launch -> uninstall all returned exit code 0 on a standard user account.
- Upgrade data survival: places=22, jobs=4, runs=6 before and after the upgrade; the next daily run added no places.
- Uninstall preserves user data: `maps.db` remained with 22 places and 5 jobs after the install folder was removed.
- Interrupted-job recovery: a run killed mid-way restarted as Paused with a recovery message; Resume continued from saved progress (found 15, new 2, unchanged 13).
- Invalid input (4/4) and provider outage (engine hidden: daily exit 4, in-app notice, actionable error) verified.
- `Microsoft.Bcl.AsyncInterfaces` version conflict fixed so the shipped assembly matches its binding redirect; build now reports 178 warnings.
- Screenshots: `Release\screenshots`.
- Detailed report: `Release\VERIFICATION.md`.

Still open:
- Most tools still use their original WinForms presentation inside the modern shell. Leads is the first rebuilt as a WebView page.
- No authorized WhatsApp session for send/join/extract/warm-up/scheduler end-to-end tests yet.
- Daily refresh currently covers Google Maps searches only; the other data sources need the same job model.
- No separate clean-machine/clean-profile install test, and no 125%/150% DPI test.
- 178 legacy warnings triaged by family (unused members/locals, unawaited async, binding redirect); not fixed individually because each legacy file needs its own regression test.
- No clean-machine/second Windows profile test.
- WhatsApp live flows need a QR scan by the user.























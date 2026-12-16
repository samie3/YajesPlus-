# Yajes Plus - Project Memory

Last updated: 2026-12-08.

## Architecture
- App: `HelloWhats.csproj` (.NET Framework 4.8, WinForms). Deploy output to `..\Out\YajesPlus`.
- UI frame: WebView2 shell (`UI\WebShell.cs`, `UI\MainWindow.cs`) hosting `HelloWhats\WebUI\` (`index.html`, `app.js`, `i18n.js`, `styles.css`).
- C# to WebView2 bridge: `WaSenderForm.WebBridge.cs`.
- WhatsApp: one embedded WebView2 session (`MainUC`, `WaSenderBrowser.singleMainUC`). Selenium uses `ChromeDriverProvisioner` and bundled `drivers\chromedriver.exe` (158.0.8127.107).
- Google Maps: `Browser.cs` (`ScrapeGoogleMapsAsync` DOM scraper, dedupe key name|phone|address); tool UI in `NewUI.cs`.
- Data: `C:\ProgramData\YajesPlus\SysFiles` (old `C:\ProgramData\WaSender_original` is migrated automatically). SQLite file `SysFiles\db.db` is accessed through `SqLiteBaseRepository`, which is compiled in a referenced lib DLL (source not in repo). Per-tool state is stored as JSON files there. Do not modify existing customer data.
- Installer: `Installer\make-wxs.ps1` generates `Installer\YajesPlus.wxs`; WiX builds a per-user MSI to `%LOCALAPPDATA%\Programs\Yajes Plus`.

## Verified commands
```
$env:DOTNET_ROOT='C:\Users\2ww\.dotnet-sdk'; $env:PATH="C:\Users\2ww\.dotnet-sdk;$env:PATH"
dotnet build HelloWhats.csproj -c Release          # 0 errors, 178 warnings (2026-12-08)
robocopy bin\Release\net48 ..\Out\YajesPlus /MIR
pwsh Installer\make-wxs.ps1
C:\Users\2ww\.dotnet\tools\wix.exe build Installer\YajesPlus.wxs -o Installer\YajesPlus-1.0.0.msi -arch x86
```
UI smoke tests live in `tests\ui-smoke\` (see its README). They are not a substitute for backend workflow tests.

## Known issues (open)
1. The 21 tool screens are still legacy WinForms/MaterialSkin inside the frame.
2. Google Maps opens in a separate "Yajes Plus Browser" window, which breaks the one-frame rule.
3. The Google Maps DOM scraper returned 5 results on one real query. Scroll completeness and selector stability are unverified.
4. No results dedupe store and no daily scheduler exist yet.
5. WhatsApp send, join, extract, warm-up and scheduler flows are not verified. They need an authorized QR session.
6. 178 legacy warnings remain, triaged by family (see Verified facts). Some legacy MessageBoxes remain.
7. Not yet tested: clean-profile install, 125%/150% DPI, downgrade/rollback.

## Verified facts (2026-12-08)
- gosom 1.30.1 Windows binary SHA-256 `6d99f69cb8d38a35cba7addd5b791fd16585d938ffb8f4fe44c1ec79feb3e773` matches the published `checksums.txt`.
- The engine needs the full Playwright set (`chromium-1248`, `chromium_headless_shell-1248`, `ffmpeg-1013`, `winldd-1007`, 789 MiB total). It downloads any missing component at startup, so the bundle must be complete. Runtime is offline afterwards.
- A real run (`Software companies in texas`, depth 1) returned 20 businesses with `place_id`, CID, phone, website and hours.
- Google returns a slightly different result set per run, so "new count" is not always 0 on a re-run. The invariant that holds is: saved-place count grows by exactly the reported new count, never by the found count. Verified twice (found=20, new=0, unchanged=20; places 29 -> 29).
- The per-user scheduled task (`YajesPlus Daily Maps`, `schtasks /Create /XML`) can be created and removed without admin rights.
- The store is `SysFiles\maps.db` (SQLite, WAL mode). Development test data is removed before release.
- The `Microsoft.Bcl.AsyncInterfaces` conflict is fixed: `lib\Microsoft.Bcl.AsyncInterfaces.dll` (10.0.0.2) is referenced explicitly and copied over the NuGet 10.0.0.0 copy after build, so the shipped file matches the generated binding redirect (0.0.0.0-10.0.0.2 -> 10.0.0.2).
- Warning baseline: 178 warnings, triaged by family - CS0649/CS0169 (unused fields), CS0219/CS0414 (unused locals/fields), CS4014 (unawaited async calls), CS1998, CS0168, CS8632 and MSB3836. None are in the new GoogleMaps, MapsBridge or WebUI code. Clearing them requires per-file regression work.
- Final UI suites: `tests\ui-smoke\full-ui-regression.mjs` (32/32 checks: all 9 routes in EN and AR with controls exercised, zero JS exceptions or console errors) and `tests\ui-smoke\leads-ui-test.mjs` (13/13).

## Decisions
- Per-user MSI (no elevation). App data stays in ProgramData.
- ChromeDriver is bundled. `System.ValueTuple` 4.0.5.0 is shipped with a binding redirect (fixes the Selenium type-initializer failure).
- Remote debugging and test-only switches are removed from production code.
- WhatsApp stays embedded. Baileys was evaluated and rejected on 2026-12-08: its root has no LICENSE file although `package.json` declares MIT, its `postinstall` downloads prebuilt binaries, and it requires Node.js 20+.
- Maps engine: `gosom/google-maps-scraper` 1.30.1 (MIT, verified). The user approved full mode, bundling the Playwright browser set. The payload is built reproducibly by `tools\gosom\fetch-gosom.ps1` and copied to `gosom\` next to the executable.
- Daily automation runs on this PC through a per-user Windows task (user approved; no admin needed). Entry point: `YajesPlus.exe --maps-daily`.
- WhatsApp stays embedded in WebView2 (user approved).
- Skill `lucian-uxui` is installed globally at `~\.agents\skills\lucian-uxui`. Snyk rates it MEDIUM (W012: it fetches component code from lucianlabs.dev at runtime). Port only elements that were reviewed, and keep their license headers.
- User rule (2026-12-08): ask before building the daily automation and any open-source backend integration.

## Open tasks (in order)
1. Rebuild each of the remaining legacy tools as a WebView page with a bridge command and a functional test (Leads is the first one done).
2. WhatsApp end-to-end tests with an authorized session (the user will scan the QR when asked).
3. Remove the separate Google Maps browser window used by the legacy extractor tools; Leads supersedes it.
4. Warning triage, clean-profile install test, DPI test, rollback test.
5. Rebuild MSI/ZIP/SHA256 after every app change and update `docs\RELEASE-STATUS.md` and `Release\VERIFICATION.md`.

## Done in this phase
- Leads WebView page with full EN/AR strings, live progress, results paging, CSV export and daily schedule controls.
- SQLite results store with place-ID upsert (no duplicates) and per-job runs.
- gosom engine integration (bundled, offline), headless `--maps-*` commands, per-user daily task.
- Functional tests: `tests\ui-smoke\leads-ui-test.mjs` (11/11 checks) and the CLI daily run.


## CI and in-app updates
- CI workflows: `.github/workflows/build-msi.yml` (GitHub) and `.gitlab-ci.yml` (GitLab) build the MSI/ZIP and hash file on every push. Installer sources are mirrored in `Installer/`; `make-wxs.ps1` accepts `-Src -Out -Icon`.
- In-app updater: `WaSenderForm.Updates.cs` (bridge commands `updates.check` / `updates.install`, UI in Settings > About). It fetches a manifest JSON `{ version, url, sha256, notes }` over HTTPS, verifies the SHA-256 of the downloaded MSI, asks the user, then applies it with msiexec and reopens the app.
- Manifest URL comes from general settings key `updateManifestUrl` or the `YAJES_UPDATE_URL` environment variable. HTTP is only accepted for loopback (local testing).


## Payload notes
- The Chromium headless shell ships only `en-US.pak` and `ar.pak` locales (43 MB of other locales were removed from `Out`, `bin` and `tools\gosom\payload`). If `tools/gosom/fetch-gosom.ps1` re-fetches the payload, delete the other locale .pak files again before packaging.

## Handoff state (2026-12-14)
This section supersedes stale status above (the file was last fully updated 2026-12-08).

- Git: local repo `D:\autos\bot\rebrand\YajesPlus`; branches `main` and `release/1.0.0`; HEAD `82e0e9b` ("WebUI polish"). No remote is configured, so nothing is on GitHub/GitLab yet.
- Tracked tree: Yajes Plus source/docs/tools only (tests were removed from the repo to keep it clean; no other project, no video production, no WaSender branding). `bin/`, `obj/` and `tools/gosom/payload/` are ignored.
- Build (verified 2026-12-14): `$env:DOTNET_ROOT='C:\Users\2ww\.dotnet-sdk'; $env:PATH="C:\Users\2ww\.dotnet-sdk;$env:PATH"; dotnet build HelloWhats.csproj -c Release -v minimal -p:UseSharedCompilation=false` -> 0 errors, 2 warnings (both pre-existing NU1903 for System.Text.Json 10.0.0).
- Deploy: `robocopy bin\Release\net48 ..\Out\YajesPlus /MIR` (run with the app closed; exit code 1 means copied files).
- WebUI source lives in `HelloWhats\WebUI\` (`index.html`, `app.js`, `i18n.js`, `styles.css`, `pages\*.js`) and is served from the WebView2 shell. The build copies it to `bin\Release\net48\WebUI`.
- Latest WebUI commit: tool deep links resolve on first load, static chrome aria labels localized through `data-i18n-aria` (EN/AR), reset-preferences closes mobile nav, table wrap scrolls, RTL phone cells are `dir="ltr"`.
- UI tests need the app running with `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333`: `node tests\ui-smoke\full-ui-regression.mjs 9333`, `node tests\ui-smoke\leads-ui-test.mjs 9333`, etc. (see `tests\ui-smoke\README.md`). The 2026-12-14 WebUI change was verified by JS syntax checks and a successful build, not by a live UI run.
- Installed app at `C:\Users\2ww\AppData\Local\Programs\Yajes Plus` was manually synced with the new WebUI (backup `WebUI.bak-20261213`); the MSI was not rebuilt.
- Known external blockers are unchanged: updater needs a release repo URL + token; status upload, AI telephony, Google People OAuth, second account, code signing need external accounts/certificates.


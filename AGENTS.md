# Yajes Plus - Project Memory

Last updated: 2026-12-16.

## Repository
- GitHub: https://github.com/samie3/YajesPlus- (default branch `release/1.0.0`, releases linked from README).
- App: `YajesPlus.csproj` (.NET Framework 4.8, WinForms). Output: `bin\Release\net48\YajesPlus.exe`.
- Tracked tree: application source (`YajesPlus\`, `YajesPlus.*\`), security/licensing (`Security\`), `lib\`, `languages\`, `assets\`, `Installer\`, `docs\`, `tools\gosom\fetch-gosom.ps1`. `bin\`, `obj\`, generated `Installer\YajesPlus.wxs`, `*.wixpdb`, `packages\` and `tools\gosom\payload\` are ignored.
- The offline Maps payload (`tools\gosom\payload`) is not tracked; fetch with `pwsh tools\gosom\fetch-gosom.ps1` before packaging a complete bundle.

## Architecture
- UI frame: WebView2 shell (`YajesPlus\UI\WebShell.cs`, `YajesPlus\UI\MainWindow.cs`) hosting `YajesPlus\WebUI\` (`index.html`, `app.js`, `i18n.js`, `styles.css`, `pages\*.js`).
- Startup: `Program.Main` starts the license check in the background and opens the visible splash (`YajesPlus.Forms\FrmSplash.cs`); data-folder preparation runs on a worker in parallel (`Program.PrepareDataFolders`). Timing can be traced with `YAJES_TRACE=1` (writes `%TEMP%\yajes-startup.log` via `YajesPlus\StartupTrace.cs`).
- Boot recovery: `WebShell` starts a 25 s watchdog after navigation; if the web interface never answers it reloads once, then recreates the WebView. `app.js` also shows a retry screen instead of an endless boot screen.
- Activation: `YajesPlus\ActivateOnline.cs` hosts `YajesPlus\WebUI\activate.html` (+ `activate.css`, `activate.js`) in a borderless WebView2 window using the same `yajes.local` virtual host and WebView2 user data folder as the shell. Bridge messages: `ready`, `activate`, `set-language`, `window-minimize`, `window-close`, `window-drag`, `open-external`. Support links: yaajes.com, help@yaajes.com, WhatsApp activation.
- C# to WebView2 bridge: `YajesPlus\YajesForm.WebBridge.cs`.
- WhatsApp: one embedded WebView2 session (`MainUC`, `YajesBrowser.singleMainUC`). Selenium uses `ChromeDriverProvisioner` and bundled `drivers\chromedriver.exe`.
- Google Maps: `YajesPlus\GoogleMaps\` (`MapsEngine`, `MapsStore`, `MapsCommands`, `MapsSchedule`) using the bundled `gosom\google-maps-scraper.exe`; results are stored in SQLite keyed by place ID.
- Data: `%PROGRAMDATA%\YajesPlus\SysFiles` (legacy folder migrated automatically at startup). SQLite file `SysFiles\db.db` is accessed through `SqLiteBaseRepository` in `lib\ProjectCommon.dll`; per-tool state is stored as JSON files there. Do not modify existing customer data.
- Licensing: `YajesPlus\LicenseGate.cs`, `LicenseConstants.cs`, `LicenseControl.cs`, `ActivateOnline.cs`, `KeyMarker.cs`, `AddKeyMarker.cs`, `Security\FingerPrint.cs`, `lib\KeySecurity.dll`.
- Installer: `Installer\make-wxs.ps1` generates `Installer\YajesPlus.wxs`; WiX builds a per-user MSI to `%LOCALAPPDATA%\Programs\Yajes Plus`.
- In-app updater: `YajesPlus\YajesForm.Updates.cs` (bridge commands `updates.check` / `updates.install`, UI in Settings > About). Manifest JSON `{ version, url, sha256, notes }` is fetched over HTTPS; the MSI SHA-256 is verified before msiexec applies it.
- Update manifest resolution: `YAJES_UPDATE_URL` env var, then general settings key `updateManifestUrl`, then default `https://github.com/samie3/YajesPlus-/releases/latest/download/update.json`.
- CI workflows: `.github/workflows/build-msi.yml` and `.gitlab-ci.yml` fetch the Maps payload, build the app, check WebUI JS syntax, build the MSI/ZIP and emit `SHA256SUMS.txt` + `update.json` as artifacts. Releases are published manually with the verified local artifacts.

## Verified commands
```powershell
# Build (0 errors; 2 pre-existing NU1903 warnings for System.Text.Json 10.0.0)
dotnet build YajesPlus.csproj -c Release -v minimal -p:UseSharedCompilation=false

# Installer
pwsh Installer\make-wxs.ps1 -Src bin\Release\net48 -Out Installer\YajesPlus.wxs -Icon app.ico
wix build Installer\YajesPlus.wxs -o YajesPlus-1.0.6.msi -arch x86

# Portable ZIP
Compress-Archive -Path bin\Release\net48\* -DestinationPath YajesPlus-1.0.6.zip -CompressionLevel Optimal

# Startup timing trace (log: %TEMP%\yajes-startup.log)
$env:YAJES_TRACE = '1'; .\bin\Release\net48\YajesPlus.exe

# Release audit (versions, names, paths, JS syntax, MSI/ZIP hashes, update.json, installed app)
pwsh -NoProfile -File tools\release-audit.ps1
```

A clean checkout of tracked files builds on its own: runtime templates/widgets live under `assets\` and are copied to the output root with the same file names.

## Versioning and releases
- Current version: 1.0.6. Bump `YajesPlus.csproj`, `Properties\AssemblyInfo.cs`, `Installer\make-wxs.ps1`, `YajesPlus\WebUI\index.html` (`#version-label`), CI artifact names and README together.
- Latest published release: v1.0.6 (https://github.com/samie3/YajesPlus-/releases/tag/v1.0.6) with MSI, ZIP, `SHA256SUMS.txt` and `update.json`. Release staging lives next to the repo in `..\Release\v<version>\`.
- Release assets: `YajesPlus-<version>.msi`, `YajesPlus-<version>.zip`, `SHA256SUMS.txt`, `update.json` updated with the MSI hash and tag URL.
- Every rebuilt MSI gets a new product code. Do not re-publish the same version with different bytes; bump the version first.
- Release procedure: build -> `make-wxs.ps1` -> `wix build` MSI -> ZIP -> hashes + staged `SHA256SUMS.txt`/`update.json` -> install MSI over the previous version and launch -> commit/push `release/1.0.0` -> create the GitHub release and upload the four assets -> run `tools\release-audit.ps1` and re-download the public assets to verify hashes.

## Decisions
- Per-user MSI (no elevation). App data stays in ProgramData.
- ChromeDriver is bundled. `System.ValueTuple` 4.0.5.0 ships with a binding redirect (fixes Selenium type-initializer failure).
- Remote debugging and test-only switches are not enabled in production code.
- WhatsApp stays embedded in WebView2. Baileys was rejected (no root LICENSE, postinstall download, Node 20+ requirement).
- Maps engine: `gosom/google-maps-scraper` 1.30.1 (MIT, verified). Full mode bundles the Playwright browser set, built by `tools\gosom\fetch-gosom.ps1` and copied to `gosom\` next to the executable.
- Daily automation runs through a per-user Windows task (no admin). Entry point: `YajesPlus.exe --maps-daily`.
- Legacy compatibility names kept only where external binaries require them: vendor DLL namespaces (`WASender`), the vendor file `%LOCALAPPDATA%\WASender\datafolder.txt`, and data migration from the legacy folder name.

## Handoff notes
- Working tree is clean at the tip of `release/1.0.0`; the installed app (`%LOCALAPPDATA%\Programs\Yajes Plus`) is the latest release.
- Customer data lives in `%PROGRAMDATA%\YajesPlus` (settings, SQLite, per-tool JSON). Never modify it during tests. The license file is `%LOCALAPPDATA%\WASenderOriginalLic\WASenderOriginalLic.lic`; to test the activation window, move it aside, test, then move it back.
- WebView2 UI debugging: set `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9222` before launching a test build, then use the DevTools protocol (e.g. `http://127.0.0.1:9222/json`). This is a test-only environment variable; production code does not enable remote debugging.
- The WebUI is served from `WebUI\` over the virtual host `https://yajes.local/`; bridge messages are `{ id, type, payload }` and replies are `{ type: "bridgeResponse", id, ok, data | error }`.
- When a UI change is made, run `node --check` on the edited JS, rebuild, and verify in the running app (English and Arabic RTL where relevant).
- The app is unsigned: SmartScreen warnings on download are expected until a code-signing certificate is available.

## Known gaps / open items
- Unified inbox across multiple accounts needs a second logged-in WhatsApp account to verify.
- Direct Google People API sync needs OAuth credentials (CSV/vCard works).
- Native WhatsApp status upload, AI telephony, second-account routing and code signing need external accounts/certificates.
- `System.Text.Json` 10.0.0 advisory NU1903: upgrade requires validating the net48 transitive set.
- Most legacy tools keep their original WinForms presentation inside the WebView2 shell.
- UI tests were removed from the repository to keep the tree product-only; do focused manual/DevTools checks for UI changes.

# START HERE

Yajes Plus is a Windows desktop WhatsApp campaign and lead-collection app (.NET Framework 4.8, WinForms shell with a WebView2 UI). One window, English and Arabic.

## Run it
- Installed copy: `%LOCALAPPDATA%\Programs\Yajes Plus\YajesPlus.exe` (per-user MSI, no admin needed).
- Development build: `D:\autos\bot\rebrand\Out\YajesPlus\YajesPlus.exe`.
- User data lives in `C:\ProgramData\WaSender_original`. The Google Maps leads store is `SysFiles\maps.db`. Logs are `maps-engine.log` and `%LOCALAPPDATA%\YajesPlus\yajesplus_crash.log`.

## Build
```powershell
$env:DOTNET_ROOT = 'C:\Users\2ww\.dotnet-sdk'
$env:PATH = "C:\Users\2ww\.dotnet-sdk;$env:PATH"
dotnet build HelloWhats.csproj -c Release
robocopy bin\Release\net48 ..\Out\YajesPlus /MIR
```

## Release package
```powershell
pwsh ..\Installer\make-wxs.ps1
C:\Users\2ww\.dotnet\tools\wix.exe build ..\Installer\YajesPlus.wxs -o ..\Installer\YajesPlus-1.0.0.msi -arch x86
```
Then rebuild the portable ZIP and `Release\SHA256SUMS.txt`, and update `Release\VERIFICATION.md`.

## Test
- `tests\ui-smoke\browser-smoke-test.ps1`: WhatsApp browser opens in the frame.
- `tests\ui-smoke\web-routes-test.ps1`: all 9 routes in English and Arabic.
- `tests\ui-smoke\tools-open-test.ps1`: all 21 legacy tools open and return.
- `tests\ui-smoke\leads-ui-test.mjs`: drives the Leads page over the WebView2 DevTools protocol (needs `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333` at launch).
- `tests\ui-smoke\gmap-e2e-test.ps1`: legacy Google Maps extractor.
- See `tests\ui-smoke\README.md` for details.

Headless Google Maps commands:
```
YajesPlus.exe --maps-daily                 # run every daily job (used by the Windows task)
YajesPlus.exe --maps-stats <json path>     # store counts per job
YajesPlus.exe --maps-job-file <json path>  # import or update a job
YajesPlus.exe --maps-job-delete <id>
YajesPlus.exe --maps-schedule <HH:mm|off>  # create or remove the "YajesPlus Daily Maps" task
```

## What is done
- The Leads workspace (Google Maps): create, edit, start, pause, cancel and resume searches. Results are stored in SQLite, keyed by Google's place ID. Re-running a search updates existing places in place, so nothing is duplicated. The table is searchable and exports to CSV.
- Daily refresh: `YajesPlus.exe --maps-daily` runs every search marked "daily" through a per-user Windows task at a chosen time. Each run re-fetches the source, merges and dedupes. Results were verified over two runs (20 found, 0 new, 20 unchanged).
- The Google Maps engine (`gosom/google-maps-scraper` 1.30.1, MIT, SHA-256 verified) and its browser set are bundled under `gosom\`. It never downloads at runtime.
- Per-user MSI install, upgrade and uninstall are verified on a standard user account. The WhatsApp browser and all 21 tools open inside the main frame.

## Rules not to break
1. Never modify or delete existing customer data. New stores get new files and idempotent upserts.
2. Keep every application-owned screen inside the main window. No detached windows, no stock MessageBoxes in new code.
3. A tool is not "done" because it opens. It needs a functional test of its actual workflow.
4. Ask before adding a new open-source backend or changing where automation runs.
5. Check the license and maintenance of any new dependency, and ship it inside the installer (no runtime downloads).
6. English and Arabic must both render for every new screen, with RTL layout.
7. Keep the build at 0 errors and do not add new warnings.
8. Run the focused test before declaring a change finished, and paste the real output.

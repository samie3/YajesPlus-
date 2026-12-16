# START HERE

Yajes Plus is a Windows desktop WhatsApp campaign and lead-collection app (.NET Framework 4.8, WinForms shell with a WebView2 UI). One window, English and Arabic.

## Run it
- Download the latest installer or portable ZIP from the [GitHub releases](https://github.com/samie3/YajesPlus-/releases/latest).
- Installed copy: `%LOCALAPPDATA%\Programs\Yajes Plus\YajesPlus.exe` (per-user MSI, no admin needed).
- User data lives under `%PROGRAMDATA%\YajesPlus\SysFiles`; the Google Maps leads store is `SysFiles\maps.db`. Logs are `maps-engine.log` and `%LOCALAPPDATA%\YajesPlus\yajesplus_crash.log`.

## Build
```powershell
dotnet build YajesPlus.csproj -c Release -v minimal -p:UseSharedCompilation=false
```

Output runs from `bin\Release\net48\YajesPlus.exe`. The small template/asset files needed by the build are tracked under `assets\`. The offline Google Maps payload (`tools\gosom\payload`, about 326 MB) is not in Git; run `pwsh tools\gosom\fetch-gosom.ps1` once before building a complete package.

## Release package
```powershell
pwsh Installer\make-wxs.ps1 -Src bin\Release\net48 -Out Installer\YajesPlus.wxs -Icon app.ico
wix build Installer\YajesPlus.wxs -o YajesPlus-1.0.4.msi -arch x86
Compress-Archive -Path bin\Release\net48\* -DestinationPath YajesPlus-1.0.4.zip -CompressionLevel Optimal
```

Attach the MSI, ZIP, `SHA256SUMS.txt` and `update.json` to the GitHub release tag `v1.0.4`. The in-app updater reads `https://github.com/samie3/YajesPlus-/releases/latest/download/update.json` by default.

## Headless Google Maps commands
```
YajesPlus.exe --maps-daily                 # run every daily job (used by the Windows task)
YajesPlus.exe --maps-stats <json path>     # store counts per job
YajesPlus.exe --maps-job-file <json path>  # import or update a job
YajesPlus.exe --maps-job-delete <id>
YajesPlus.exe --maps-schedule <HH:mm|off>  # create or remove the "YajesPlus Daily Maps" task
```

## What is done
- Leads workspace (Google Maps): create, edit, start, pause, cancel and resume searches. Results are stored in SQLite, keyed by Google's place ID. Re-running a search updates existing places in place, so nothing is duplicated. The table is searchable and exports to CSV.
- Daily refresh: `YajesPlus.exe --maps-daily` runs every search marked "daily" through a per-user Windows task at a chosen time. Each run re-fetches the source, merges and dedupes.
- The Google Maps engine (`gosom/google-maps-scraper` 1.30.1, MIT, SHA-256 verified) and its browser set are bundled under `gosom\`. It never downloads at runtime.
- Per-user MSI install, upgrade and uninstall are verified on a standard user account. The WhatsApp browser and all tools open inside the main frame.
- License activation (`LicenseGate`, `LicenseControl`, `ActivateOnline`, `Security\FingerPrint.cs`) is part of the product source.

## Rules not to break
1. Never modify or delete existing customer data. New stores get new files and idempotent upserts.
2. Keep every application-owned screen inside the main window. No detached windows, no stock MessageBoxes in new code.
3. A tool is not "done" because it opens. It needs a functional test of its actual workflow.
4. Ask before adding a new open-source backend or changing where automation runs.
5. Check the license and maintenance of any new dependency, and ship it inside the installer (no runtime downloads).
6. English and Arabic must both render for every new screen, with RTL layout.
7. Keep the build at 0 errors and do not add new warnings.
8. Run the focused test before declaring a change finished, and paste the real output.

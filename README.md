# Yajes Plus

WhatsApp campaigns, leads and automation in one Windows desktop app. WhatsApp Web runs inside the app, the interface is available in English and Arabic (right-to-left), and your data stays on your PC.

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
![Version](https://img.shields.io/badge/version-1.0.18-0b7265)

## Download

Get the latest build from the [releases page](https://github.com/samie3/YajesPlus-/releases/latest).

- **Installer (recommended):** `YajesPlus-<version>.msi`. Installs for the current user without admin rights and adds Desktop and Start menu shortcuts.
- **Portable:** `YajesPlus-<version>.zip`. Unzip the whole folder and run `YajesPlus.exe` from it.
- Each release also has `SHA256SUMS.txt` and the `update.json` manifest used by in-app updates.

Requirements: Windows 10 or 11 with the WebView2 Evergreen Runtime (included with Windows 11).

The build is not code-signed yet, so Windows SmartScreen may warn on first launch. Choose **More info**, then **Run anyway**.

## First run

1. Open **Yajes Plus** and enter your license key.
2. Go to **Accounts** and scan the WhatsApp QR code from your phone (**Settings > Linked devices**).
3. Import contacts, write a message in **Compose**, and start a campaign from **Campaigns**.

The [user guide](docs/USER-GUIDE.md) covers every page and tool.

## Features

- **Campaigns** to contacts or groups, with message variants, variables such as `[NAME]` and `[DATE]`, pacing and live progress.
- **Contacts** from Excel, CSV, pasted numbers or your WhatsApp account, with automatic de-duplication.
- **Leads** from Google Maps with saved searches, a daily refresh and CSV export.
- **Auto reply and AI reply** with rule-based answers and any OpenAI-compatible model, local or hosted. API keys are encrypted with Windows DPAPI.
- **Toolbox**: group finder and joiner, member extraction, number checker, account warm-up, broadcasts, templates, schedules and more.
- **Safety Center**: pause all automation, a send cooldown and a daily message cap shared by every tool.

## Screenshots

| Overview | نظرة عامة |
|---|---|
| ![Overview in English](docs/screenshots/home-en.png) | ![Overview in Arabic](docs/screenshots/home-ar.png) |
| ![Campaigns](docs/screenshots/campaigns-en.png) | ![Tools](docs/screenshots/tools-en.png) |

## Building from source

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
pwsh Installer\make-wxs.ps1 -Src bin\Release\net48 -Out Installer\YajesPlus.wxs -Icon app.ico -Version 1.0.18 -EngineId 1.30.1-1248
wix build Installer\YajesPlus.wxs -ext WixToolset.Util.wixext -o YajesPlus-1.0.18.msi -arch x86
```

The [Build Yajes Plus](.github/workflows/build-msi.yml) workflow does all of this on every push to a `release/**` branch and on pull requests, and uploads the MSI, ZIP, Google Maps engine zip, checksums and update manifest as artifacts.

## Project layout

| Path | Contents |
|---|---|
| `YajesPlus/` | Application code. `YajesForm.*.cs` holds the commands behind each page. |
| `YajesPlus/WebUI/` | The interface: `index.html`, `app.js`, `i18n.js`, `styles.css` and one script per tool in `pages/`. |
| `YajesPlus/GoogleMaps/` | Google Maps search runner, storage and daily schedule. |
| `languages/` | Strings for the remaining native dialogs. |
| `lib/`, `assets/` | Third-party libraries, helper executables, templates and data files copied next to the app. |
| `Installer/` | WiX source generator for the per-user MSI. |
| `tools/gosom/` | Scripts that build and pack the Google Maps engine download. |

App data lives in `C:\ProgramData\YajesPlus`. Most exports are saved to `Documents\Yajes Plus\Exports`.

## Notes

- WhatsApp's Terms of Service apply to automation. Keep volumes reasonable and message people who expect to hear from you.
- Status posting, telephony and direct Google account sync depend on external services and are not part of this build.

## License

© Yajes Plus. All rights reserved. Bundled third-party components keep their own licenses; the Google Maps engine ([gosom/google-maps-scraper](https://github.com/gosom/google-maps-scraper)) is MIT-licensed and its notices come with the engine download. WhatsApp Web sending uses [WPPConnect wa-js](https://github.com/wppconnect-team/wa-js) (Apache-2.0, notice in `wa/LICENSE-wa-js.txt`), and the phone number ranges in `YajesPlus/Contacts/PhoneMetadata.cs` come from [Google libphonenumber](https://github.com/google/libphonenumber) (Apache-2.0, notice in the file).

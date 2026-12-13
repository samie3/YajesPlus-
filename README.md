# Yajes Plus

**WhatsApp campaigns, leads and automation in one desktop workspace.**

A Windows desktop app that runs WhatsApp Web inside the app, with a modern WebView2 interface, English and Arabic (RTL), and a local-first design: your data stays on your PC.

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4?logo=windows&logoColor=white)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/language-C%23%2012-239120?logo=csharp&logoColor=white)
![WebView2](https://img.shields.io/badge/UI-WebView2-0078D4)
![Languages](https://img.shields.io/badge/languages-English%20%7C%20العربية-0b7265)
![Version](https://img.shields.io/badge/version-1.0.3-0b7265)

---

## ✨ What it does

| | |
|---|---|
| 💬 **Campaigns** | Send to contacts or groups, with message variants, templates and variables (`[NAME]`, `[PHONE]`, `[DATE]`, …), pacing and live progress. |
| 🧠 **Smart composer** | WhatsApp-style preview, template library, saved native buttons, character count and clear delivery state. |
| 📥 **Audiences** | Import Excel/CSV or paste numbers, dedupe automatically, and keep an organised contact and group base. |
| 🗺️ **Leads** | Google Maps collection stored in SQLite: create, run, pause, resume, daily schedule, searchable results and CSV export. |
| 🤖 **AI & auto-reply** | AI-assisted replies and rule-based auto-replies, with API keys protected by Windows DPAPI. |
| 🧰 **27 tools** | Group finder/joiner, member extraction, warm-up, broadcasts, number checker, templates, schedules and more. |
| 👥 **Accounts** | Multiple WhatsApp accounts with per-account proxies, kept in one keep-alive registry. |
| 🛡️ **Safety center** | Pause all automation, 14-day send cooldown and a daily message cap enforced across tools. |
| 🌍 **English + العربية** | Full dictionary parity with RTL layout and Arabic-safe typography. |
| 🔒 **Local-first** | No cloud account required. Credentials use DPAPI; the UI bridge only runs on this PC. |

---

## 📸 Screens

<table>
  <tr>
    <td align="center"><img src="docs/screenshots/home-en.png" width="420" alt="Overview (English)"><br><sub>Overview · English</sub></td>
    <td align="center"><img src="docs/screenshots/home-ar.png" width="420" alt="Overview (Arabic)"><br><sub>نظرة عامة · العربية (RTL)</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/screenshots/campaigns-en.png" width="420" alt="Campaigns"><br><sub>Campaigns</sub></td>
    <td align="center"><img src="docs/screenshots/tools-en.png" width="420" alt="Toolbox"><br><sub>Toolbox · 27 tools</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/screenshots/contacts-en.png" width="420" alt="Contacts"><br><sub>Contacts & groups</sub></td>
    <td align="center"><img src="docs/screenshots/settings-en.png" width="420" alt="Settings"><br><sub>Settings</sub></td>
  </tr>
</table>

More screens and before/after pairs are in [`docs/screenshots/`](docs/screenshots).

---

## 🚀 Quick start

**Installed app:** run **Yajes Plus** from the Start menu (per-user install, no admin needed).

**Portable build:** `..\Out\YajesPlus\YajesPlus.exe` next to the project, or the released ZIP.

**Final executable:** [`dist/YajesPlus.exe`](dist/YajesPlus.exe) · version `1.0.3.0` · SHA-256 `D69566062DECBA6B78090F17F625142C94C7DF4BCEE5FFAC55465745F4AAE6EF`.

> The executable is the launcher; the `WebUI\` folder and the DLLs next to it are part of the app. Use the MSI/ZIP for a complete install.

---

## 🛠️ Build from source

Requirements: Windows 10/11, .NET SDK 8 (or newer) with the .NET Framework 4.8 targeting pack, WebView2 Evergreen Runtime.

```powershell
$env:DOTNET_ROOT = 'C:\Users\2ww\.dotnet-sdk'
$env:PATH = "C:\Users\2ww\.dotnet-sdk;$env:PATH"
dotnet build HelloWhats.csproj -c Release -v minimal -p:UseSharedCompilation=false
```

Output: `bin\Release\net48\YajesPlus.exe`.

Deploy the runnable folder (close the app first):

```powershell
robocopy bin\Release\net48 ..\Out\YajesPlus /MIR
```

Installer (WiX):

```powershell
pwsh Installer\make-wxs.ps1
C:\Users\2ww\.dotnet\tools\wix.exe build Installer\YajesPlus.wxs -o Installer\YajesPlus-1.0.3.msi -arch x86
```

---

## ✅ Tests

UI and functional tests live in [`tests/`](tests); see [`tests/ui-smoke/README.md`](tests/ui-smoke/README.md).

```powershell
# Start the app with the DevTools port open
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'

node tests\ui-smoke\full-ui-regression.mjs 9333   # all routes, EN + AR
node tests\ui-smoke\leads-ui-test.mjs 9333         # Leads workspace
```

---

## 🏗️ Architecture

```
YajesPlus.exe
├─ WinForms shell ............ WebView2 frame, tray, single-instance, updates
├─ WebUI .................... HTML/CSS/JS pages and 27 tool modules
├─ Bridge ................... C# ⇄ JavaScript command layer
├─ WhatsApp engine .......... embedded WhatsApp Web + Selenium/ChromeDriver
├─ Leads engine ............. bundled Google Maps scraper (gosom, MIT)
├─ Data ..................... SQLite stores + JSON state in ProgramData
└─ Installer ................ WiX per-user MSI
```

- **UI:** `HelloWhats\WebUI\` (`index.html`, `app.js`, `i18n.js`, `styles.css`, `pages\*.js`)
- **Bridge:** `HelloWhats\WaSenderForm.WebBridge.cs`
- **Entry form:** `HelloWhats\WaSenderForm.cs`
- **Data:** `C:\ProgramData\YajesPlus\SysFiles` (SQLite + JSON)
- **Docs:** [`docs/START-HERE.md`](docs/START-HERE.md) · [`AGENTS.md`](AGENTS.md) · [`docs/USER-GUIDE.md`](docs/USER-GUIDE.md)

---

## 🔐 Privacy & security

- Everything runs locally; the UI bridge is limited to this PC.
- AI keys and proxy passwords are encrypted with Windows DPAPI.
- Settings and stores are written atomically.
- External links from the embedded shell are allowlisted.

See [`docs/SECURITY-AUDIT.md`](docs/SECURITY-AUDIT.md).

---

## ⚠️ Known limits

- Status/story upload, AI telephony, Google People OAuth, multi-account inbox routing and code signing need external accounts, APIs or certificates.
- Auto-reply timing, voice notes and native buttons inside WhatsApp Web need a live connected account and real messages.
- A WhatsApp Terms of Service applies to automation; use responsibly.

---

## 📄 License

© Yajes Plus. All rights reserved. Third-party components keep their own licenses; the bundled Google Maps engine is MIT (`gosom/google-maps-scraper`) and its notices ship with the app.

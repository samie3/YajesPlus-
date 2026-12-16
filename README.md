# Yajes Plus

**WhatsApp campaigns, leads and automation in one desktop workspace.**

A Windows desktop app that runs WhatsApp Web inside the app, with a modern WebView2 interface, English and Arabic (RTL), and a local-first design: your data stays on your PC.

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4?logo=windows&logoColor=white)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/language-C%23%2012-239120?logo=csharp&logoColor=white)
![WebView2](https://img.shields.io/badge/UI-WebView2-0078D4)
![Languages](https://img.shields.io/badge/languages-English%20%7C%20العربية-0b7265)
![Version](https://img.shields.io/badge/version-1.0.5-0b7265)

---

## ⬇️ Download

**[Download the latest release for Windows](https://github.com/samie3/YajesPlus-/releases/latest)**

- **Installer (recommended):** [YajesPlus-1.0.5.msi](https://github.com/samie3/YajesPlus-/releases/download/v1.0.5/YajesPlus-1.0.5.msi) — per-user install, no admin needed. It installs the app, a **Desktop** shortcut and a **Start menu** shortcut.
- **Portable:** [YajesPlus-1.0.5.zip](https://github.com/samie3/YajesPlus-/releases/download/v1.0.5/YajesPlus-1.0.5.zip) — unzip the whole folder and run `YajesPlus.exe` inside it.
- Every release includes [SHA256SUMS.txt](https://github.com/samie3/YajesPlus-/releases/download/v1.0.5/SHA256SUMS.txt) and `update.json` for in-app updates.

> Do not download `YajesPlus.exe` by itself: it needs the DLLs, `WebUI\` and `languages\` folders that come with the MSI or ZIP.

**Install in three steps:** download and run `YajesPlus-1.0.5.msi`, open **Yajes Plus** from the Desktop or Start menu, then scan the WhatsApp QR code inside the app and activate your license. Windows may show a SmartScreen prompt because the build is unsigned: choose **More info → Run anyway**.

Requirements: Windows 10/11 and the WebView2 Evergreen Runtime (preinstalled on Windows 11).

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

More screens are in [`docs/screenshots/`](docs/screenshots).

---

## 🛠️ Build from source

Requirements: Windows 10/11, .NET SDK 8 (or newer) with the .NET Framework 4.8 targeting pack, WebView2 Evergreen Runtime, and WiX v4 (`dotnet tool install --global wix`) for the installer.

```powershell
dotnet build YajesPlus.csproj -c Release -v minimal -p:UseSharedCompilation=false
```

Output: `bin\Release\net48\YajesPlus.exe` with the `WebUI\`, `languages\` and `drivers\` folders next to it.

The offline Google Maps engine payload (`tools\gosom\payload`) is not stored in Git because of its size. Run `pwsh tools\gosom\fetch-gosom.ps1` once before packaging a complete bundle.

Installer and portable ZIP:

```powershell
pwsh Installer\make-wxs.ps1 -Src bin\Release\net48 -Out Installer\YajesPlus.wxs -Icon app.ico
wix build Installer\YajesPlus.wxs -o YajesPlus-1.0.5.msi -arch x86
Compress-Archive -Path bin\Release\net48\* -DestinationPath YajesPlus-1.0.5.zip -CompressionLevel Optimal
```

---

## ✅ Verification

Release 1.0.3 was verified end-to-end: every UI route in English and Arabic, all 27 tool pages, EN/AR dictionary parity, live WhatsApp checks, DPAPI key storage, updater hash rejection and installer byte-identity. Release 1.0.4 carries the same application with cleaned repository naming, build-ready runtime assets and an enabled update channel. Release 1.0.5 adds a modern WebView2 activation window (English and Arabic, support links), a visible lightweight startup splash and a boot watchdog that recovers a stalled web interface. Details are recorded in [`docs/RELEASE-STATUS.md`](docs/RELEASE-STATUS.md).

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

- **UI:** `YajesPlus\WebUI\` (`index.html`, `app.js`, `i18n.js`, `styles.css`, `pages\*.js`)
- **Bridge:** `YajesPlus\YajesForm.WebBridge.cs`
- **Entry form:** `YajesPlus\YajesForm.cs`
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

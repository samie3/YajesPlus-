# Yajes Plus for Mac (preview)

The macOS version of Yajes Plus. It lives in [`mac/`](../mac) and has its own release line (tags `mac-v*`,
GitHub **prereleases**), separate from the Windows app (tags `v*`, `build-msi.yml`), which it does not change.

## Download

From the [Releases page](https://github.com/samie3/YajesPlus-/releases), the newest `mac-v*` prerelease:

| Mac | File |
| --- | --- |
| Apple Silicon (M1, M2, M3, M4 and later) | `YajesPlus-mac-<version>-arm64.dmg` |
| Intel | `YajesPlus-mac-<version>-x64.dmg` |

`SHA256SUMS.txt` next to them holds the checksums (`shasum -a 256 -c SHA256SUMS.txt`).
Not sure which Mac you have? Apple menu > About This Mac: "Chip: Apple M…" is Apple Silicon, "Processor: Intel" is Intel.

Needs macOS 12 Monterey or later and **Google Chrome** (the app sends through WhatsApp Web in Chrome).

## Installing an app that is not signed by Apple yet

The preview is signed ad hoc, not with an Apple Developer ID, so macOS Gatekeeper asks once before the first open.

1. Open the `.dmg` and drag **Yajes Plus** onto **Applications**.
2. Open it once, in one of these ways:
   - **macOS 14 Sonoma or older:** in Applications, right-click (or Control-click) Yajes Plus > **Open** > **Open**.
   - **macOS 15 Sequoia or newer:** right-click > Open no longer skips the warning. Open the app once and press
     **Done**, then go to **System Settings > Privacy & Security**, scroll down and press **Open Anyway** next to
     Yajes Plus, and confirm with your password.
   - **Terminal (any version):** `xattr -dr com.apple.quarantine "/Applications/Yajes Plus.app"`, then open it normally.
3. After the first time it opens like any other app.

"Yajes Plus is damaged and can't be opened" means the download is still quarantined: use the Terminal command above.

The same steps (English and Arabic) are in the disk image as "Read me first".

## How it works

- **Window:** a native macOS window ([Photino.NET](https://github.com/tryphotino/photino.NET), which uses the system
  WKWebView) shows the **same web interface as the Windows app** (`YajesPlus/WebUI`, used as it is, not copied). A
  small shim (`mac/web/mac-shim.js`, `mac.css`) gives the page the same `postMessage` bridge that WebView2 gives it on
  Windows, and hides what the Mac version does not have yet.
- **Engine** (`mac/src/Engine`, .NET 8, no window code, builds and is tested on any OS): the bridge router, the bulk
  send run (pace, pauses, stop/resume, history, send again), the licence check, and WhatsApp.
- **Shared code:** the phone parser and country metadata, file import (Excel, CSV, text, vCard, JSON), message
  variables, spintax, the WhatsApp readiness rules, the wa-js result parsing, the app links and the licence gate are the
  Windows app's own files, **linked** from `YajesPlus/` into the Mac build, so both apps behave the same. Changing one
  of those files changes both apps, and the Mac CI runs on every pull request that touches `mac/`.
- **WhatsApp:** WhatsApp Web in Google Chrome, driven by Selenium. Selenium Manager finds the installed Chrome and its
  driver. The page scripts are the same `assets/wa/*.js` files the Windows app injects with WebView2; on the Mac they
  run through the Chrome DevTools protocol. The Chrome profile, and with it the phone link, is kept in
  `~/Library/Application Support/YajesPlus/WhatsApp/Chrome`.
- **Data:** `~/Library/Application Support/YajesPlus` (settings, licence, send history, logs). Deleting that folder
  resets the app.

## What works on the Mac (1.0.28)

The Mac app shows the Windows interface (the five-section navigation) and does, the same way as Windows:

- **Sending:** the Send page and the Campaigns page: numbers pasted, from the clipboard, imported from a file or taken
  from a saved list; the message with variables and spintax; review; live progress, pause, resume, stop; the run
  survives a restart; **send again** to the ones not sent; campaign reports, saved as CSV to Downloads (1.0.28; Excel
  export asks for CSV in plain words).
- **Several WhatsApp accounts:** add, rename, link by QR, connect all, choose the default and which account sends;
  a campaign reroutes to another linked account when one drops. Each account has its own Chrome profile.
- **Contacts:** the central contacts database (import with the usual dedup, edit, delete, export), saved lists and
  the blocklist. Since 1.0.28 (Windows 1.0.26/1.0.27 parity): **smart lists** that fill themselves (city, category,
  source, tag, date added, words; refreshed from the contacts at most every 20 s and always right before a send);
  **removed contacts are kept** and can be restored from the Contacts footer (pasting or importing a removed number
  brings it back; an opted-out contact stays opted out).
- **No double sends** (1.0.28): every run (Send page, Campaigns, schedules) sends once per person, by the number
  actually sent: 05…, 5…, 966…, +966…, 00966… and Arabic digits are one person, across manual lists, smart lists,
  picked and typed numbers.
- **Plain errors** (1.0.28): the same wording as Windows (AR + EN) instead of technical text.
- **Scheduled campaigns:** create, edit, clone, start now, reports; missed runs are caught up after a restart.
- Arabic and English, right-to-left included.
- The **licence gate**: the same licence server and product as Windows, the same activation page. The machine id is
  the Mac's own, so **a Mac needs its own activation** (one licence seat).

## Windows only (for now)

- **Google Maps search** (its search engine is a Windows program). Search on Windows, export the leads to Excel or
  CSV, then import the file in Contacts on the Mac.
- Attachments (images, files, voice), message templates and message buttons
- Google sign-in (Contacts sync, Sheets, Calendar), reading contacts and chats from WhatsApp
- Auto reply, AI reply, the inbox, Broadcast Studio, the send queue, the Safety Center
- Account warm-up and group warm-up, proxies per account
- WhatsApp group tools (finder, joiner, create groups, add members, active members, poll results, link checker)
- The extractors and checkers (number checker, social media finder, website contacts, chat export, Google CSV maker)
- In-app updates (on the Mac, download the new `.dmg` and drag it to Applications again; your data stays)

Opening one of these on the Mac gives a short note that it is in the Windows app only, instead of failing silently.

## Building

On a Mac with the .NET 8 SDK:

```bash
mac/scripts/build-app.sh arm64      # or x64
# -> mac/out/arm64/Yajes Plus.app and mac/out/YajesPlus-mac-<version>-arm64.dmg
```

Tests and checks that run anywhere (Linux included):

```bash
cd mac/tests/Engine.Tests && dotnet run -c Release            # engine tests, pretend WhatsApp page
cd mac/src/App && dotnet run -c Release -- --smoke            # app files + local page server
cd mac/src/App && dotnet run -c Debug -- --serve 5055         # the interface in any browser (developer mode)
```

App switches: `--version`, `--smoke`, `--smoke-window` (opens the real window and checks the page <-> app bridge both
ways; macOS only), `--probe-whatsapp [seconds]` (opens real WhatsApp Web in Chrome and reports what it sees).

### CI and releases (`.github/workflows/build-mac.yml`)

- Runs on pull requests that touch `mac/**` or the workflow, on pushes to branch `mac`, and on tags `mac-v*`.
  It never runs for the Windows `v*` tags.
- Two jobs on the Intel runner (`macos-15-intel`), one per architecture. Each runs the engine tests, builds the app
  and the `.dmg`, and checks the bundle (architecture, Info.plist, signature) and the disk image (including the signature
  of the app inside it). The Intel build is also run: `--smoke`, `--smoke-window` (with a screenshot, uploaded as an
  artifact) and `--probe-whatsapp` (information only). The Apple Silicon build is cross-built there, because Apple
  Silicon runners (`macos-latest`, `macos-15`) did not start this repository's jobs; to run it on Apple Silicon, start
  the workflow by hand (Actions > Build Yajes Plus for Mac > Run workflow), which adds the `arm64-native` job.
- **Releasing:** set `<Version>` in `mac/Directory.Build.props`, merge, then tag the commit `mac-v<version>`. The tag
  run publishes a GitHub **prerelease** (never marked latest, so the Windows release stays the main download and the
  Windows auto update is not affected) with both `.dmg` files and `SHA256SUMS.txt`.

## Signing and notarization (needs the owner)

Without Apple signing, every user has to do the first-open steps above. Removing them needs an **Apple Developer
Program** membership (US$99 per year) in the owner's name:

1. Create a **Developer ID Application** certificate and export it as a `.p12`.
2. Add repository secrets: the `.p12` (base64), its password, the identity name, and an App Store Connect API key (or
   Apple ID + app-specific password + team id) for notarization.
3. In CI: import the certificate into a temporary keychain, run `build-app.sh` with
   `MAC_SIGN_IDENTITY="Developer ID Application: …"` and add `--options runtime` (hardened runtime) with entitlements
   that allow JIT for .NET (`com.apple.security.cs.allow-jit`, `allow-unsigned-executable-memory`,
   `disable-library-validation`), then `xcrun notarytool submit --wait` the `.dmg` and `xcrun stapler staple` it.

Until then the app is ad hoc signed (`codesign -s -`), which is enough for it to run once the quarantine is cleared.

## Still needs a real Mac

CI proves the app builds, its window opens and its page talks to the app on both architectures. Not proven by CI,
and worth a check by hand on a real Mac before telling customers:

- Linking a real phone by QR and sending to real numbers (CI never uses a real WhatsApp account).
- Activating a real licence on a Mac.
- The first-open steps on macOS 15 and 26 with a `.dmg` downloaded through a browser.
- Look and feel on a Retina screen, dark mode, Arabic text.

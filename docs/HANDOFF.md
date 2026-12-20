# Yajes Plus: handoff for the next developer

Kept up to date on every push of the working branch. Read this first, then `README.md`.

## Current state (updated 20 Dec 2026)

- Shipped: **1.0.10** (tag `v1.0.10`, = `release/1.0.0` at `118b0ca`). 1.0.11 to 1.0.13 were integrated on work branches only (never tagged): `app-1.0.11` -> `ux-1.0.12` -> `ux-1.0.13` (`79d5ae0`).
- In progress: **1.0.14** on branch `rel-1.0.14` (created from `ux-1.0.13` at `79d5ae0`), pull request into `release/1.0.0`. Version is already 1.0.14 in `YajesPlus.csproj`, `Properties/AssemblyInfo.cs` and the README badge.
- Do not tag or publish from a work branch. A release is made by pushing the tag `v<version>` on the integrated branch; the workflow then publishes the GitHub release.

### 1.0.14 plan and progress (keep this list current on every push)

| # | Item | State |
|---|---|---|
| A1 | Main window refuses to run without a valid activation (not only the splash) | done: `LicenseSession.cs` (set only by a server-accepted check), `YajesForm.Activation.cs` (OnLoad gate), CI check `UiShots gate` -> `gate.json` |
| A2 | Activation page delay: measure before/after in CI, guard against regressions | done: 2.5 s -> 0.5 s (see "Activation screen timing"); CI now fails above 1.5 s |
| A3 | Quick filter dialog and old Settings window moved to the Web UI (AR + EN) | todo |
| A4 | plus.yaajes.com terms/goodbye live; links consistent | done (see "Web addresses") |
| B1 | Local-first data audit; .NET 8 evaluation | todo |
| B3 | Crash-safe sending queue (SQLite) + "Resume campaign" + tests; Hangfire evaluation | todo |
| B6 | Velopack evaluation (must coexist with MSI + update.json); OV cloud signing step (SSL.com eSigner) that runs only when secrets exist | todo |

Owner rules for this round: super light, modern, smart; never break what works today. Keep the current WhatsApp Web sending as the default (no WAHA/Baileys). Do not touch PRs #5 to #8, `store/msix`, `feat/*`, `dev/1.1.0`; no tag, no release publish, no repo visibility change. No Azure Artifact/Trusted Signing (not available to individuals in Saudi Arabia).

### Activation (A1, A2)

- `LicenseSession.IsActive` is the only "activated" flag. It is turned on only by `LicenseSession.Accept(result)` with a result the license server accepted (`LicenseControl.CheckLicenseFile` in the splash, `LicenseControl.CheckLicense` on the activation screen). `FrmSplash.CompletadoSucc` just reads it.
- `YajesForm.OnLoad` checks it before anything loads. Not active: it opens `ActivateOnline` (now without a splash argument); if that closes without a valid key, the window closes unseen (Load handlers, Shown, the Web UI, schedules and background services never run).
- CI: `UiShots.exe gate` opens the main window in-process without activation and checks: activation screen shown, main window never shown, workspace not loaded, main window closed after the activation screen was closed (`gate.json` in the `ui-evidence` artifact). `UiShots forms` (screenshots of the workspace) marks its own test process as activated through reflection; the shipped app has no such switch.

### Activation screen timing (A2)

Time from process start to "activation-ready" (page answered), real installed exe on the CI runner, from `ui-evidence/timings.md`:

| Build | Run | first start | 2nd | 3rd | Arabic |
|---|---|---|---|---|---|
| 1.0.11 (`app-1.0.11`, run 50495543031) | before | 2.59 s | 2.65 s | 2.48 s | 2.48 s |
| 1.0.13 (`ux-1.0.13`, run 50631623361) | after the host change | 0.53 s | 0.45 s | 0.48 s | 0.75 s |

The 2 s came from the page host `yajes.local`: ".local" names wait on a multicast name lookup before the first request. 1.0.13 serves the pages from `yajes.localhost` (never looked up) and prewarms the WebView2 environment during the splash. 1.0.14 keeps that and makes CI fail when the activation screen takes more than 1.5 s (`ui-evidence.ps1 -ActivationLimit`). 1.0.14 numbers: see the CI runs listed under "1.0.14 CI runs".

### Web addresses (A4)

All live and checked on 20 Dec 2026 (HTTP 200): https://plus.yaajes.com/terms/ (Arabic), https://plus.yaajes.com/en/terms/, https://plus.yaajes.com/goodbye/ (Arabic), https://plus.yaajes.com/en/goodbye/. `yaajes.com/p/terms` still redirects (302) to the Arabic terms page. The app uses only the plus.yaajes.com language pages, with the trailing "/" (no redirect):
- `YajesPlus/AppLinks.cs`: `TermsArabic`, `TermsEnglish`, `Goodbye`, `GoodbyeEnglish` (the one source).
- `WebUI/app.js` `termsUrl()` and `WebUI/activate.js` read `termsAr` / `termsEn` from `AppLinks.ForWeb()`; there is no separate `TERMS_URL` constant any more.
- Google sign-in privacy link: `YajesForm.Google.cs` uses `AppLinks.Terms(rtl)`.
- Installer: `Installer/make-wxs.ps1` reads `$GoodbyeUrl` from the `Goodbye` line of `AppLinks.cs` (Arabic page; it links to English).

## Branches

| Branch | What it is |
|---|---|
| `release/1.0.0` | Last shipped release line (v1.0.10, `118b0ca`). Pushes here build automatically. Target of the 1.0.14 pull request. |
| `rel/1.0.10`, `rel/1.0.11` | Older integration branches (1.0.10). |
| `app-1.0.11`, `ux-1.0.12`, `ux-1.0.13` | 1.0.11 to 1.0.13 work, integrated in that order, never tagged. Do not start from `app-1.0.11`. |
| `rel-1.0.14` | 1.0.14 work (this round). |
| `store/msix` (PR #5, Microsoft Store MSIX, signed free by Microsoft), `feat/*`, `dev/1.1.0`, PRs #5 to #8 | Owner's separate work. Leave them alone. |

## Build

Windows: see README "Building from source".

Linux or macOS (compile check only, no installer):

```
dotnet build YajesPlus.csproj -c Release -p:EnableWindowsTargeting=true
```

Expect 0 errors. Source files keep the line endings they already have (most C# files in `YajesPlus/` are CRLF, newer files LF); do not convert them, it makes diffs unreadable.

## Test

- **CI** (`.github/workflows/build-msi.yml`, "Build Yajes Plus"): runs on pull requests, on pushes to `release/**`, on `v*` tags, and on demand (Actions > Build Yajes Plus > Run workflow, or `POST /repos/samie3/YajesPlus-/actions/workflows/build-msi.yml/dispatches {"ref":"<branch>"}`).
  It builds, checks the Web UI scripts, builds the MSI, installs it on a clean Windows runner and runs about 120 checks (first start, activation, upgrade from the previous release with the app open, Google Maps search, uninstall). Artifacts:
  - `yajes-plus-<version>`: MSI, ZIP, Maps engine zip, `SHA256SUMS.txt`, `update.json`.
  - `installer-test-logs`: full test log.
  - `ui-evidence`: real screenshots of the installed app's windows, cold start time and memory (`tools/uishots`, CI only, not shipped).
- A change is ready when three consecutive CI runs on the same commit are green.

## Release

1. Merge the pull request into its `rel/<version>` branch.
2. Version lives in `Properties/AssemblyInfo.cs`, `YajesPlus.csproj` and the README badge; release notes in `docs/release-notes/<version>.md` (the workflow uses this file as the release text and for the in-app update notes).
3. Push tag `v<version>` on that commit. The workflow publishes the release with the MSI, ZIP, engine zip, checksums and `update.json`. Installed apps find it through `YajesPlus/ReleaseFeed.cs`.

## Where things are

- Every web address the app opens: `YajesPlus/AppLinks.cs` (the installer reads the goodbye page from it).
- Release location: `YajesPlus/ReleaseFeed.cs`.
- Interface: `YajesPlus/WebUI/` (`app.js`, `i18n.js` with English and Arabic, `styles.css`, `pages/`). The C# side of each page is in `YajesPlus/YajesForm.*.cs`.
- Messages from background work to the main window (dialogs and toasts in the interface language): `YajesPlus/YajesForm.Notices.cs`.
- Release notes: `docs/release-notes/`.
- 1.0.11 interface audit (which old windows are still reachable and what was done with them): `docs/release-notes/1.0.11.md` for users; the developer audit is summarised under "Open items" below.

## Sending and schedules (ux2/sending, 1.0.12)

- One source of truth for the WhatsApp window: `YajesPlus/WhatsAppSession.cs` (Find / FindFor / CanServe). A campaign reuses the connected window when it can send from the chosen accounts and only closes it (quietly, no "disconnected" toast) when it cannot. Pages read the live state with `YAJES.ui.whatsapp()` / `ui.whatsappConnected()` and the `yajes:connection` event.
- Schedules are started by the app itself (timer in `YajesForm.Schedules.cs`, every 15 s, same 3-minute window as before) while Yajes Plus is open or minimized. `ScheduleChecker.exe` (vendor helper with the old green window) is still installed for upgrade/uninstall compatibility but is never started; a copy left running by an older version is stopped and its `RUnONStartUpScheduleChecker` Run entry removed. Schedules do not run while the app is fully closed.
- Quick send: route `quick-send` (`WebUI/pages/quick-send.js`, strings in `i18n-sending2.js`, styles in `sending2.css`), the "Send" nav item and Home's "New message". It uses `campaign.start` with `firstMessageOnly`.

## Open items (1.0.11)

- Campaign run windows (RunSingle, RunGroup): moved into the main window on `ux/runner` (route `campaign-run`, results in `campaign-results`, C# side `YajesForm.CampaignRun.cs` + `CampaignRun.cs`; the run windows stay hidden and keep the sending logic). The quick filter dialog (shown when "filter numbers before sending" is on) and the old Settings window still use the old look.
- Activation check to be enforced by the main window itself, not only by the splash screen.
- Activation page load time to be cut.
- Terms and goodbye pages on plus.yaajes.com: published and live (checked 20 Dec 2026), see "Web addresses".

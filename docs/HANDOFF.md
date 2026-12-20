# Yajes Plus: handoff for the next developer

Kept up to date on every push of the working branch. Read this first, then `README.md`.

## Current state (updated 19 Dec 2026)

- Shipped: **1.0.9** (tag `v1.0.9`). **1.0.10** is integrated on `rel/1.0.10` (CI green, not tagged).
- In progress: **1.0.11** on branch `app-1.0.11`, pull request into `rel/1.0.11` (base `118b0caf7a22797fdafd6052d954c44d9d3be30c`, which is 1.0.10).
- Do not tag or publish from a work branch. A release is made by pushing the tag `v<version>` on the integrated branch; the workflow then publishes the GitHub release.

## Branches

| Branch | What it is |
|---|---|
| `release/1.0.0` | Last shipped release line (v1.0.9). Pushes here build automatically. |
| `rel/1.0.10` | 1.0.10, integrated and green, not tagged. |
| `rel/1.0.11` | Target of the 1.0.11 pull request (same commit as `rel/1.0.10`). |
| `app-1.0.11` | 1.0.11 work in progress. |
| `store/msix`, `feat/*`, PRs #5 to #8 | Owner's separate work. Leave them alone. |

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
- Terms and goodbye pages on plus.yaajes.com are not confirmed published.

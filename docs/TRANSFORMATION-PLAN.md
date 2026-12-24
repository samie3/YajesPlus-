# Yajes Plus: transformation plan (P0 to P3) and where it stands

> **Current status (24 Dec 2026): see `docs/NEXT-STEPS.md`.** P0, P1 and most of P2/P3 shipped in v1.0.26. The status below is the original 23 Dec snapshot.

Status as of 23 Dec 2026. Compared against `release/1.0.0` (v1.0.21, the Arabic-first six-screen UI) and PR #33 (`hark/1.0.23-p0`, P0 work in progress, stacked on PR #32 `hark/1.0.22`). Read with `docs/HANDOFF.md`.

## The owner's brief, in short

**Rule:** inspect, diagnose, plan, implement, test. Don't rebuild blindly. Never hide a backend failure behind the UI. Follow WhatsApp rules (consent, opt-out, platform limits) and Google API rules.

| Priority | What it covers |
|---|---|
| **P0: Critical functionality** | WhatsApp multi-account: every account shows in every module (accounts 2 and 3 were missing in warm-up), with its identity, status, health and capacity, a way to pick it, automatic disconnect detection and reconnect, and never a false "connected". Multi-number campaigns: sender checkboxes, per-account limits, a reliable queue, per-account tracking, no duplicates, working pause/resume/stop/cancel, accurate counters, retry and rate limits. Start/Stop/Pause that actually work. A backend queue and background sync: active campaigns refresh every 3 to 5 s, account, contact and queue status update by themselves, last-sync times show, no duplicate jobs, no full page reloads. Reliable scheduling: date, time and timezone, optional repeats, cancel and edit, survives closing or restarting the app, a confirmation, and no dependence on notification permission. |
| **P1: Data integration** | Google Maps lead import from one search box (business type + location). Fields map automatically into the shared contacts database and are available everywhere at once. Dedup by reliable identifiers, an import preview with conflict handling, progress and results, automatic sync, a kept source and import history, and a reconnect/config screen the user can act on when Google credentials or permissions are missing. The flow is Maps -> Contacts -> Audience -> Groups -> Campaigns, and nothing is entered twice. |
| **P2: UX/UI** | A layout that fits the window (100dvh, scrolling inside panels, 1280 to 1920 px desktop, no sideways overflow). A compact dashboard with an Account Health status bar (WhatsApp, Connected accounts, Queue, Security, Sync; expandable), audience numbers, group stats, quick actions, recent campaigns with live progress, a WhatsApp overview and sync info. A two-column campaign composer: audience, senders, schedule, settings and capacity on the left; editor, variable chips, attachments, live WhatsApp preview and validation on the right. Sidebar favorites (star, unstar, reorder, per user, recent tools, badges). One icon set (Lucide or Phosphor, 1.5 px stroke, 20/24 px). Tooltips that explain what a control is, what clicking it does, and what it needs or affects. Arabic RTL and English LTR, with the garbled Arabic fixed. Modals sized correctly with no clipping, plus search, select all / deselect all, a selected count and a sticky Cancel/Confirm footer (the contact picker was reported). |
| **P3: Final quality** | Hover and active states, skeleton loaders, live counters, progress, contextual notifications, empty states, onboarding, optimistic UI that rolls back on failure, and clear confirmations before destructive actions. Performance, accessibility and error handling: every action shows loading, really runs, then shows success or an error the user can act on and recover from. No dead buttons, fake success, endless spinners or silent failures. Full end-to-end regression testing (multiple accounts, Maps -> Audience, a personalized multi-account campaign, pause/resume/stop, schedule + restart, disconnect/reconnect, permission and API failures, RTL/LTR, modals, small screens), backed by automated tests. |

**Acceptance:** it feels like premium enterprise SaaS. No scrolling that isn't needed. Information is entered once. Accounts are consistent everywhere and multiple accounts work. Every control is real. Schedules survive closing and restarting the app. Data syncs by itself. Favorites are per user. Every important button has been checked. Errors are visible and recoverable. Existing features and data stay intact.

## How to read the status

- **Done**: in released code (`release/1.0.0`) and not dependent on a live WhatsApp account.
- **Code done, real-PC pending**: in released code, but it touches WhatsApp and has not been confirmed on a real PC with a real account. CI has no WhatsApp account, so nothing that sends, connects or probes WhatsApp counts as plain Done.
- **In PR #33**: committed on `hark/1.0.23-p0` (not merged). Every one of these items still needs the real-PC test.
- **In PR #33 (planned)**: listed in the PR #33 plan but not pushed as of PR head `770878f`. That head has P0.1 (account registry) and P0.2+3 (multi-number + controls). Still to come: P0.4 scheduling, P0.5 quick fixes (partly in), P0.6 tests, P0.7 version and handoff.
- **Partial**: part of it exists (the notes say what). **Not started**: nothing found in the code.

## P0: Critical functionality

| Item | Status | Where / notes |
|---|---|---|
| All accounts shown in every module (accounts 2 and 3 in warm-up, group warm-up, send, campaigns, auto reply, sync, broadcast) | In PR #33 | `WhatsAppAccounts.cs` (registry: every saved account stays open in its own WebView2 tab of one hidden container), `WebUI/p0.js` (`YAJES.accounts`, live `yajes:accounts` event), `pages/warm-up.js`, `pages/group-warm-up.js`, `YajesForm.WarmUp.cs`. Released 1.0.21 kept one "current" window (`Utils.waSenderBrowser`), so other accounts were invisible. |
| Account identity (number, profile name) and status / health | In PR #33 | `Accounts/AccountStatus.cs` (connecting / connected / logged-out / error + detail), `p0.js statusHtml`, `p0.css`. |
| Capacity per account (left today) | In PR #33 | `Sending/SendLedger.cs` (`Remaining`, daily cap per number), shown as "left today" in `p0.js`. |
| Account selection per module | In PR #33 | `YajesForm.AccountUse.cs` (`SysFiles\account-use.json`: auto reply, sync, broadcast), `p0.js pickerHtml`. |
| Automatic disconnect detection and reconnect | In PR #33 | Per-account probe timer in `WhatsAppAccounts.cs`. Released code has single-account auto-connect / reconnect after sleep (`YajesForm.AutoConnect.cs`, 1.0.17), which is code done, real-PC pending. |
| Never a false "connected" | In PR #33 | "Connected" is set only by a page probe that saw the chats (`AccountStatus.cs`, `WhatsAppAccounts.cs`). |
| Multi-number campaigns: sender checkboxes | In PR #33 | `pages/quick-send.js` (`p0-senders`, shown above More options when there are 2+ accounts). Released: account choice hidden under More options; the old `RunSingle` loop switched every N. |
| Per-account limits | In PR #33 | `SendLedger.cs` (daily cap per number applied on every path), `Sending/AccountRotation.cs` (skips accounts that are signed out or at their limit). |
| Reliable queue, duplicate prevention | Code done, real-PC pending (+ PR #33) | Released: `SendQueue.cs` (`%LOCALAPPDATA%\YajesPlus\send-queue.db`, crash-safe resume, never twice; CI `tools/tests/send-queue`). PR #33 makes the queue idempotent per account. |
| Per-account tracking | In PR #33 | `pages/campaign-run.js accountsHtml` (sent in this run, status, left today per sender), `CampaignRun.cs`. |
| Pause / resume / stop / cancel take effect at once | In PR #33 | `Sending/RunControl.cs` (200 ms slices, also during batch pauses and number checks; safety pause = pause; persisted). Released: buttons exist (`campaign-run.js`) but the run only checked between recipients, so a 5-minute pause ignored Stop. |
| Accurate counters | Partial | Released run page has a 1 s ticker (`YajesForm.CampaignRun.cs`). PR #33 adds per-account counts. Home's recent campaigns refresh only every 30 s (`app.js home`). |
| Retry | Code done, real-PC pending (+ PR #33) | Released: "Send again to the ones not sent" (1.0.20, `CampaignRun.cs`). PR #33 retries only temporary failures (`SendLedger.IsTemporaryFailure`), never numbers that aren't on WhatsApp, are blocked, or are in cooldown. |
| Rate limits / pace | Code done, real-PC pending (+ PR #33) | Released: pace presets, batch pauses, Safety Center daily cap and 14-day cooldown (`YajesForm.Safety.cs`). PR #33 applies the cap everywhere and starts the cooldown only after a confirmed send. |
| Active campaign refresh every 3 to 5 s | Partial | 1 s on the run page; Home uses 30 s for campaigns and 15 s for accounts (`app.js` 1040-1180). No shared refresh loop. |
| Account / contact / queue status update by themselves | Partial (accounts in PR #33) | Host pushes `state` (`PushWebState`, `YajesForm.WebBridge.cs`) after changes. PR #33 adds the live `accounts` event. The queue status on Home is polled. |
| Last-sync timestamps | Not started | No last-sync value anywhere in WebUI. |
| No duplicate jobs | Partial | One campaign at a time; schedules remember started ids (`YajesForm.Schedules.cs schedulesStarted`); Maps jobs are deduped by place id. No general job registry. |
| No full page reloads | Done | Single-page Web UI (`app.js render()` re-renders the current view only). Check that the full-view re-render doesn't reset scroll or focus. |
| Scheduling: date and time | Done | `pages/schedules.js`, `YajesForm.Schedules.cs` (in-app scheduler, 15 s tick). |
| Scheduling: timezone | Not started | Uses the PC's local time; no zone is shown or stored. |
| Scheduling: optional repeats | Not started | Only Maps saved searches have a daily refresh (`GoogleMaps/MapsSchedule.cs`); campaigns don't repeat. |
| Scheduling: cancel / edit | Done | `schedules.save` (name and time only), `schedules.delete`, `clone`, `startnow`. |
| Scheduling survives closing / restarting the app | In PR #33 (planned) | Released: runs only while the app is open; marked missed after 3 min, with "Send now" (`YajesForm.Schedules.cs`). PR #33 item 4 plans an app-owned schedule table, a catch-up prompt, and an optional tray icon + start with Windows. Not pushed yet. |
| Scheduling: confirmation | Done | Toast "Schedule updated" / saved (`schedules.js`). |
| Scheduling: no dependence on notification permission | Done | In-app timer; `ScheduleChecker.exe` and notifications are no longer used (`YajesForm.Schedules.cs`). |

## P1: Data integration

| Item | Status | Where / notes |
|---|---|---|
| One search box (business type + location) | Partial | `pages/leads.js quickSearch`: two fields (what / where) build "X in Y", plus presets and a full saved-search dialog. Engine is the local gosom scraper (`GoogleMaps/MapsEngine.cs`), so no Google API key is needed. |
| Automatic field mapping | Partial | Maps -> contacts copies only phone + name (`YajesForm.MapsBridge.cs AddMapsLeadsToContacts`, `YajesForm.SavedViews.cs LeadsViewToContacts`). Address, website, category, rating and place id stay in the leads DB. The file import wizard guesses columns (`YajesForm.ContactImport.cs`, CI `tools/tests/contact-import`). |
| Import into the shared contacts DB | Partial | Manual "Add to contacts" button. "Contacts" are rows of the main WinForms grid (`gridTargets`, persisted by the vendor library); leads live in a separate Maps store (`GoogleMaps/MapsStore.cs`). There's no central contacts database. |
| Available everywhere at once | Partial | `PushWebState` after adding refreshes the open pages. |
| Dedup by reliable identifiers | Partial | Leads: by Google place id. Leads -> contacts: by raw digits only (`MapsDigits`), so `0501234567` and `966501234567` aren't treated as the same person. `Contacts/PhoneNormalizer.cs` exists but isn't used for this. |
| Import preview and conflict handling | Partial | File import has a preview (`contact-import.preview`). Maps -> contacts has no preview, and a name conflict on an existing number is silently skipped. |
| Progress and results | Partial | Maps search progress events and result counts. Add-to-contacts returns added and landline counts only. |
| Automatic sync | Not started | The daily Maps refresh updates leads only; new leads don't flow into contacts or Audience lists. |
| Keep source and import history | Not started | Contacts have no source field and there's no import log. Leads keep their search (job id). |
| Actionable reconnect / config UI when Google credentials or permissions are missing | Partial | Settings Google card: connect / reconnect / disconnect, a "missing permission" note per feature, and an unavailable state (`app.js` 3155-3240, `Google/GoogleConfig.cs`). Pages that use Google (Contacts sync, Sheets) don't show an inline fix. |
| Maps -> Contacts -> Audience -> Groups -> Campaigns, nothing entered twice | Partial | Leads can be saved as an Audience list (`audience.list-from-text`) or sent to straight away, but each step is manual and the list is a snapshot. |

## P2: UX/UI

| Item | Status | Where / notes |
|---|---|---|
| Viewport-aware layout (100dvh, inner scroll, 1280 to 1920, no horizontal overflow) | Partial | `styles.css` uses `100vh` (not `dvh`); inner scroll areas use `calc(100vh - N)`; breakpoints at 900 / 1100 px (`ux21.css`). No automated check across widths (`tools/uishots` takes screenshots at one size). |
| Account Health status bar (WhatsApp, Connected accounts, Queue, Security, Sync; expandable) | Partial | Home has a health card in the side column with WhatsApp / Accounts / Queue / Safety rows (`app.js homeHealthRows`). There's no Sync row, it isn't a top bar, it doesn't expand, and Accounts counts saved accounts, not connected ones (PR #33 has the data). |
| Audience numbers, group stats | Partial | Contacts and groups counts only (`app.js home`, `ov-audience`). |
| Compact quick actions | Done | Four tiles plus paste (`app.js home quick`). |
| Recent campaigns with live progress | Partial | Last 4 with sent/total, refreshed every 30 s, no progress bar. |
| WhatsApp overview and sync info | Partial | A WhatsApp row in the health card; no sync info. |
| Two-column campaign composer (left: audience, groups, senders, schedule, settings, capacity; right: editor, variable chips, attachments, live preview, validation) | Partial | 1.0.21 Campaigns studio: editor beside the launch panel + preview (`app.js composerParts / campaigns`, `compose3.css`); Quick send is two columns (`pages/quick-send.js`); phrase and variable library in `composer-kit.js`. The arrangement doesn't match the brief, and capacity per sender comes with PR #33. |
| Sidebar favorites (star / unstar / reorder, per user, recent tools, badges) | Partial | Star / unstar on Tools tiles, with favorites + recent strips at the top of Tools (`app.js toolTile`, `toggleFavorite`). Saved in the WebView's localStorage (per Windows user). Removed from the sidebar in 1.0.21. No reorder, no badges. |
| One icon set (Lucide or Phosphor, 1.5 px, 20/24 px) | Not started | Own inline SVG map (`app.js ICONS`, `TOOL_ICONS`), stroke 1.8. |
| Meaningful tooltips | Partial | About 44 `title=` in `app.js`, tool descriptions as tooltips. Not systematic and not written as what / on click / impact. |
| Arabic RTL / English LTR | Code done, real-PC pending | 1.0.21 Arabic-first `dir=rtl`, `ltr()` / `ltrNumbers` for numbers in Arabic text (`app.js`, `ux21.css`, `i18n-ux21.js`). The Arabic RTL real-PC check from 1.0.20/1.0.21 is still open. |
| Fix garbled Arabic (mojibake) | Partial (needs reproduction) | No garbled strings found in repo sources (scan of .cs/.js/.html/.json). File import decodes Windows-1256 (`Contacts/ContactFileReader.cs`). The owner's reported screens aren't identified: likely vendor DLL texts, exports, or old data. Needs screenshots or the exact screen. |
| Modals: correct size, no clipping | Partial (+ PR #33 for the contact picker) | `.modal` has `max-height: calc(100vh - 40px)` (`styles.css`). PR #33 `p0.css .p0-wide-modal` makes the picker wide with a scrolling body. Other modals haven't been checked. |
| Contact picker: search, select all / deselect all, selected count, sticky Cancel/Confirm | Partial (+ PR #33) | Released: search, "Select shown", "Clear", picked count (`audience-picker.js`). PR #33: sticky footer and width. There's no "Select all" (only "shown") and no Cancel that discards changes. |

## P3: Final quality

| Item | Status | Where / notes |
|---|---|---|
| Hover / active micro-interactions | Partial | CSS transitions in `styles.css` / `ux21.css`; not consistent across pages. |
| Skeleton loaders | Not started | None; loading shows text ("Loading…"). |
| Live counters and progress | Partial | Run page and Maps jobs only. |
| Contextual notifications | Partial | `ui.toast` everywhere; there's no per-context notification center. |
| Empty states | Done | `emptyState()` in `app.js`, Leads and Audience empty cards. |
| Onboarding | Done | Getting-started checklist on Home (1.0.19) and guided tours (`tour.js`). |
| Optimistic UI with rollback | Not started | Actions wait for the bridge reply. |
| Meaningful destructive confirmations | Partial | `confirmAction(title, body, …)` is used on deletes (e.g. a Maps search); not audited everywhere. |
| Performance | Partial | Virtualized contact and lead tables (`contacts-plus.js`, `leads.js` blocks), startup trace (`StartupTrace.cs`); no budgets or measurements in CI. |
| Accessibility | Partial | About 122 `aria-` attributes in `app.js`, focus styles; no audit or keyboard-only pass. |
| Error handling (loading, real backend, success, actionable error, recovery; no dead buttons, fake success, endless spinners, silent failures) | Partial | Bridge errors become toasts; WebUI mock bridge check (`tools/webui-check`). PR #33 item 6 plans a bridge command coverage test. No dead-button sweep. |
| End-to-end regression (multi accounts, Maps -> Audience, multi-account campaign, pause/resume/stop, schedule + restart, disconnect/reconnect, permission/API failures, RTL/LTR, modals, small screens) | Partial | CI has unit tests (send queue, phone parser, contact import, wa-bridge, readiness, data migration), the installer test, and UiShots screenshots. PR #33 item 6 adds rotation, pause/cancel, cooldown, cap and scheduler tests (planned; not in the PR head yet). No end-to-end run against real WhatsApp is possible in CI. |

## Counts

| Priority | Items | Done | Code done, real-PC pending | In PR #33 | Partial | Not started |
|---|---|---|---|---|---|---|
| P0 | 26 | 5 | 3 | 11 (one planned, not pushed) | 4 | 3 |
| P1 | 11 | 0 | 0 | 0 | 9 | 2 |
| P2 | 14 | 1 | 1 | 0 (2 partials improved by #33) | 11 | 1 |
| P3 | 12 | 2 | 0 | 0 | 8 | 2 |

P0 "Partial" includes "accounts / contacts / queue status" (accounts are in PR #33). P2 "Partial" includes the two modal items that PR #33 improves.

## Recommended order of work for P1 to P3

**Dependencies:** merge PR #32, then PR #33, after its real-PC checklist. Every batch below branches from `release/1.0.0` **after #33 is merged**. They all touch `app.js`, `YajesForm.*.cs` and the bridge, which PR #33 also changes, and B3, B5 and B6 use its account registry and live `accounts` event. One PR per batch, one version each, published as a pre-release until its real-PC checks pass.

### P1: data

**B1 (1.0.24) Central contacts store.**
- Scope: a `contacts` table in `%LOCALAPPDATA%\YajesPlus\Data\SysFiles` (SQLite) keyed by normalized E.164 (`Contacts/PhoneNormalizer.cs`), with name, extra fields, source (manual / file / maps / google / inbox), first and last import id, and opt-out. An `imports` table holds the history. A one-time copy of the existing grid contacts (`gridTargets`) and lists (`contact-lists.json`), copied rather than moved, following the `DataMigration.cs` pattern. The grid becomes a view of the table.
- Main files: new `Contacts/ContactStore.cs`, `YajesForm.WebContacts.cs`, `YajesForm.Audience.cs`, `YajesForm.ContactImport.cs`, `contacts-plus.js`.
- Tests: normalization dedup (`05…` = `9665…`), idempotent import, migration of an existing profile, opt-out kept.
- Real-PC: upgrade a 1.0.23 install with contacts and lists. Every contact and list is still there, and a campaign to a list sends to the same people.

**B2 (1.0.25) Maps -> Contacts pipeline.**
- Scope: one search box that parses "dentists in Riyadh", with the two fields kept under More. All lead fields map to contacts with source=maps and the place id. A preview with new / already there / conflict (name differs) and a choice per conflict. Progress and a results summary. An import history page. An "Add new leads automatically" switch on a saved search.
- Main files: `pages/leads.js`, `YajesForm.MapsBridge.cs`, `YajesForm.SavedViews.cs`, `GoogleMaps/MapsStore.cs`, B1 store.
- Tests: field mapping, conflict resolution, re-running a search adds no copies.
- Real-PC: a real Maps search runs into the preview, the import lands in Contacts and Audience, and running it again adds nothing.

**B3 (1.0.26) Audience auto-sync, last-sync, Google fix-it.**
- Scope: lists can be saved as rules ("source=maps search X", "imported this week") that update by themselves. A host `sync` event with last-sync times (contacts, leads, Google, accounts) reuses the PR #33 event pattern. Every page that needs Google shows an inline "Reconnect / grant permission" card when the token or scope is missing, and when the build isn't configured.
- Main files: `YajesForm.Audience.cs`, `audience-picker.js`, `YajesForm.GoogleSync.cs`, `pages/google-sync.js`, `app.js`.
- Tests: rule lists re-evaluate after an import; a missing scope gives an actionable error, not a generic failure.
- Real-PC: revoke Google access in the Google account, then the app shows Reconnect and recovers.

### P2: UX

**B4 Layout + icon set.**
- Scope: `100dvh` shell, inner scroll only, no sideways overflow. One bundled offline Lucide subset (ISC license) at 1.5 px, 20/24 px, replacing `ICONS` / `TOOL_ICONS`.
- Main files: `index.html`, `styles.css`, `ux21.css`, `app.js`.
- Tests: a UiShots / `webui-check` matrix at 1280×720, 1366×768, 1440×900, 1600×900 and 1920×1080 in AR and EN, failing on `scrollWidth > clientWidth`.
- Real-PC: 125% / 150% Windows scaling.

**B5 Dashboard.**
- Scope: a top Account Health bar (WhatsApp | Connected n/m from the registry | Queue | Safety | Sync, with the last time from B3), expandable to the current rows. Recent campaigns get live progress bars through the push event; group stats are added.
- Main files: `app.js home`, `ux20-overview.css` / `ux21.css`.
- Depends on: #33 and B3.

**B6 Two-column composer.**
- Scope: left column: audience / groups, senders (PR #33 checkboxes + capacity), schedule (PR #33 scheduling + the P0 timezone / repeat leftovers), settings. Right column: editor, variable chips, attachments, live WhatsApp preview, inline validation.
- Main files: `app.js composerParts / campaigns`, `compose3.css`, `composer-kit.js`, `pages/quick-send.js`.
- Tests: payload unchanged (`campaign.start` contract), validation blocks an empty or invalid send.
- Real-PC: one personalized two-account campaign.

**B7 Favorites, tooltips, modals, garbled Arabic.**
- Scope:
  - Favorites move back into the sidebar, with star / unstar, drag + keyboard reorder, recent tools, and badges (running campaign, disconnected accounts). They're stored per Windows user in `Data` instead of localStorage.
  - A tooltip pass (what / on click / requires).
  - A modal audit: every modal sized, with a sticky footer, true Select all / Deselect all, a count, and Cancel that discards.
  - Garbled Arabic: get the owner's screenshots, then fix at the source (vendor strings, exports with a UTF-8 BOM, old data).
- Main files: `index.html`, `app.js`, `audience-picker.js`, `styles.css`, `i18n*.js`.
- Tests: favorites order survives a restart; every modal fits at 1280×720.

### P3: quality

**B8 States and feedback.** Skeleton loaders on lists and cards; optimistic toggles with rollback (favorites, auto-reply on/off, list edits); clear confirmation text for destructive actions; contextual notifications; an empty-state audit. Main files: `app.js`, page scripts, CSS.

**B9 Error handling, accessibility, performance.**
- Scope:
  - Command coverage: every `data-action` has a handler, and every bridge command returns a visible error with a next step (building on the PR #33 item 6 test).
  - A dead-button sweep in `tools/webui-check` (click every button against the mock bridge; fail on no response or on an endless spinner).
  - Offline axe-core audit and keyboard-only pass.
  - Performance budgets: startup, and rendering 10k contacts and 5k leads.
- Tests: all in CI.

**B10 Regression suite + real-PC protocol.**
- Scope: mock-bridge end-to-end flows in CI: Maps import -> Audience, a multi-account campaign with pause/resume/stop, schedule + app restart (scheduler table), simulated disconnect / reconnect, permission and API failures, RTL/LTR, modals, small screens. Plus `docs/REAL-PC-TEST.md`: one scripted pass on a real PC with 2 to 3 WhatsApp accounts and two test numbers, which closes every "real-PC pending" row above.
- Depends on: all earlier batches.

**Suggested order:** #32 -> #33 (its real-PC checklist) -> B1 -> B2 -> B3 -> B4 -> B5 -> B6 -> B7 -> B8 -> B9 -> B10. B4 can run alongside B1 to B3 (it touches only layout and icons) if its PR lands after #33.

**Still open in P0 after #33:** a timezone shown and stored with each schedule, optional repeating schedules, last-sync timestamps, and one shared 3 to 5 s refresh for active campaigns on Home. These are small, so fold them into B3 (sync) and B6 (schedule part of the composer), or add a short 1.0.23.x follow-up.

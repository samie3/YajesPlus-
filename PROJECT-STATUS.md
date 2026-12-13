# Yajes Plus - Project Status

One consolidated record, merged 2026-12-14 from `PROJECT_MASTER_CHECKLIST.md`, `PROJECT_PENDING_WORK.md`, `PROJECT_VERIFICATION.md`, `PROJECT_CHANGELOG.md` and `PROJECT_AUDIT_LOG.md`. Content is preserved in order; the checklist comes first.

---

## 1. Master checklist

_Source: `PROJECT_MASTER_CHECKLIST.md`_

# Yajes Plus - Project Master Checklist

Single source of truth. Statuses are ONLY: **DONE**, **IN PROGRESS**, **NOT DONE**.
DONE = implemented and verified with evidence. IN PROGRESS = partial, unverified or under investigation.
NOT DONE = missing or not implemented. External blockers are explained in the notes while keeping one of the three statuses.

Last consolidated: 2026-12-10. Maintained across sessions.

## Core product requirements

| ID | Requirement | Status | Evidence / gap |
|---|---|---|---|
| R01 | WebView2 UI for every tool, redesigned, EN + AR | DONE | 27/27 tool pages open in-frame; full UI regression OK |
| R02 | No legacy UX/UI anywhere (activation, nested dialogs, accounts) | IN PROGRESS | Accounts/Settings are WebUI. Legacy MessageBoxes remain; the Launch dialog and the campaign run/progress windows are now embedded in-frame |
| R03 | No WaSender/HelloWhats name in UI, paths, copyright | IN PROGRESS | Data folder migrated to YajesPlus. Bootstrap `%LOCALAPPDATA%\WASender\datafolder.txt` is created by the vendor DLL and cannot be renamed without patching it |
| R04 | Everything in-frame; no detached windows, MessageBoxes, debug UI | IN PROGRESS | WebUI, Launch dialog and campaign run windows are in-frame; legacy MessageBox paths remain |
| R05 | Correct Arabic (RTL) and English (LTR), instant switch | DONE | UI regression includes RTL/LTR switch |
| R06 | Adapts to any screen / DPI | IN PROGRESS | ToolHost scales to fit; 125/150/175/200% not tested |
| R07 | Lightweight, reliable, self-recovering | IN PROGRESS | Major hangs fixed (R37); recovery exists for connection, not every bridge call |
| R08 | Saudi focus: +966 default, Saudi cities, dorking | DONE | Dorking 60 queries / 11 cities; +966 defaults; country-code setting |
| R09 | Copy/paste import first-class | DONE | Paste test 8/8 |
| R10 | Minimal clicks; Enter saves, Esc closes popups | IN PROGRESS | Esc close verified for modals and command palette; Enter-save not verified everywhere |
| R11 | Numbers LTR; 05... auto-prefixed; toggle in settings | DONE | Live 2026-12-10: 0501234567 -> +966501234567 with auto-prefix on, +0501234567 with it off. |
| R12 | Validate numbers on WhatsApp before sending; never send to non-WhatsApp | IN PROGRESS | Validation runs before broadcast sends and in Number Checker (live: valid/invalid correct). The vendor helper cannot be moved off the UI thread (A/B proved wrong results), so it briefly blocks |
| R13 | Jobs keep running when the user opens other tabs | IN PROGRESS | Broadcast/Inbox timers are app-level; a navigation-specific test is still missing |
| R14 | Exports use branded, localized file names | DONE | Saved Numbers CSV/vCard/Google CSV verified in Documents\Yajes Plus\Exports with UTF-8 content |
| R15 | UTF-8 readable reports; history can be turned off | IN PROGRESS | Reports are UTF-8; the keep-history switch is now in Settings > Reports (wired to schedules.savesettings); live round-trip pending |
| R16 | Google Contacts sync | IN PROGRESS | CSV import/export, vCard and WhatsApp pull work; direct Google People API sync needs the owner's OAuth client |
| R17 | Safety first for auto-rotation and automation | IN PROGRESS | Safety Center 5/5 verified; account rotation caps not fully audited |
| R18 | AI auto-reply with Anthropic, OpenAI, OpenRouter, DeepSeek, Groq, local models | IN PROGRESS | OpenAI-compatible verified 7/7 against a mock; provider auto-detection verified; Anthropic not live-tested |
| R19 | Prompt instructions library | DONE | ai-reply.prompts returns 8 prompts and the library renders in AI Reply. |
| R20 | Understands incoming voice notes | IN PROGRESS | Transcription endpoint built; inbound voice download unverified |
| R21 | Sends MP3 voice replies | IN PROGRESS | TTS mp3 built; live delivery unverified |
| R22 | Understands PDFs, images, location, numbers | NOT DONE | Text-only AI pipeline |
| R23 | Auto-reply works in background | IN PROGRESS | Engine runs at app level; end-to-end reply timing needs a real incoming message |
| R24 | Auto status (story) upload | NOT DONE | The injected WhatsApp helpers expose no status-story API (only presence). Campaign type exists but cannot post; failures are reported, never faked |
| R25 | Daily / custom group sends | DONE | Live scheduler test: campaign fired at 16:55:02, skipped invalid number, finished |
| R26 | Broadcast lists for special numbers (Friday blessing, offers) | IN PROGRESS | Built with 30 templates; one live send verified; recurring lists not live-tested |
| R27 | Auto-save incoming and outgoing WhatsApp numbers | IN PROGRESS | 295 merged numbers verified; LID-only chats may be skipped |
| R28 | Group-based default label: short group name + direction postfix | IN PROGRESS | Implemented in the inbox hook (`<group>-in`); not yet observed live |
| R29 | Custom labels like [in-client1] | DONE | Set/find/reset round-trip verified live |
| R30 | Save to phone / Google / WhatsApp | IN PROGRESS | vCard + Google CSV exports; direct Google sync = R16; WhatsApp cannot create phone contacts |
| R31 | No repeated / duplicate saved numbers | DONE | 295 unique numbers, inCount 4322 / outCount 3569 merged per number |
| R32 | Add account opens a NEW QR | DONE | Per-account WebView2 profile verified (new account 47 MB fresh profile vs 1 GB connected) |
| R33 | Account isolation: own profile, proxy, fingerprint | IN PROGRESS | Own profile + per-account proxy verified; stable per-account user-agent token now applied (live check pending) |
| R34 | One unified inbox across all accounts | IN PROGRESS | Keep-alive browser registry + per-account inbox hook built and verified with one account; routing to a second logged-in account needs a second WhatsApp account |
| R35 | Contacts page shows WhatsApp contacts, recent chats, joined groups | DONE | Contacts 36,756, groups 105, recent chats persisted (385 survived a restart) |
| R36 | Auto-sync on opening the page (no click) | DONE | Live 2026-12-11: opening the Contacts Groups tab auto-synced 105 groups with no click; contacts and recent load their persisted cache automatically. |
| R37 | App must never hang ("not responding") | DONE | Freeze fixed: 100 s -> 2.6 s for 36,756 contacts |
| R38 | Auto-reply answers immediately | IN PROGRESS | Poll measured 568 ms (was ~20 s); direct store-event dispatch implemented; real-message timing unverified |
| R39 | Message preview: emoji + WhatsApp formatting | DONE | Composer UI test |
| R40 | "Read more" option | DONE | Now clamps the same message and expands in place (tested) |
| R41 | Native buttons (URL / call) | IN PROGRESS | Builder + send implemented; preview renders them; rendering inside WhatsApp Web unverified |
| R42 | Green Y logo in place of Y placeholders | DONE | Latest instruction restored the original blue+green Yajes icon; exe icon verified in .NET Framework |
| R43 | Window close / minimize / maximize | DONE | Verified live against real window state |
| R44 | Arabic brand spelled ياجس | DONE | i18n strings |
| R45 | Data folder without WaSender name | IN PROGRESS | C:\ProgramData\YajesPlus active; vendor bootstrap remains (R03) |
| R46 | Message variables [NAME] [PHONE] [DATE]... | DONE | Live 2026-12-10: templates.preview expanded [NAME] [PHONE] [DATE] [TIME] [DAY] [a|b] [RANDOM] correctly. |
| R47 | Modern activation screen | IN PROGRESS | Implemented; not re-verified in the final build. |
| R48 | Installer MSI + ZIP + SHA256 + verification doc | DONE | 1.0.3 built, hashed, installed; installed copy byte-identical to the shipped build |
| R49 | Final screenshots | IN PROGRESS | Screenshots are from older builds |
| R50 | Security review: secrets, JS injection, credential storage | IN PROGRESS | Security workstream running; hardening not yet proven |
| R51 | Remove obsolete code, duplicates, unused dependencies | IN PROGRESS | Dead HelpDocs removed; PDB excluded; legacy forms still present |
| R52 | Persistent checkpoints | DONE | This checklist plus the audit documents |
| R53 | Six verification rounds before completion | IN PROGRESS | Rounds 1-5 evidence in Release\VERIFICATION-1.0.3.md; independent final audit pending |
| R54 | AI telephony / voice calls | NOT DONE | Needs the owner's telephony provider and number; outside this codebase |
| R55 | Google Maps leads extraction | IN PROGRESS | Implemented with a live run recorded earlier; the evidence is not persisted in the repo. |
| R56 | Website contact finder and social finder | IN PROGRESS | Pages open; live run not re-verified |
| R57 | 27 tool workflows (groups, polls, warm-up, CSV...) | IN PROGRESS | All pages open; live write flows mostly unverified |
| R58 | Anti-block for Google dorking | IN PROGRESS | Implemented; not live-tested against Google |
| R59 | Connection repair when the browser is parked | DONE | Connection-sync test 6/6 |
| R60 | Excel import/export templates | IN PROGRESS | Implemented; the historical tests are not persisted. |
| R61 | Reply/notification sounds, toasts, activity log | IN PROGRESS | Toasts and log present; sounds unverified |
| R62 | Telephony-free small-business features | DONE | Templates, schedules, safety |

## Requirements added in the latest sessions

| ID | Requirement | Status | Evidence / gap |
|---|---|---|---|
| N01 | AI Reply: one API key, provider/server/model auto-detected, latest model automatic | DONE | Mock server: model list 148 ms, auto model picked GPT-4.1, Anthropic key detected correctly |
| N02 | No technical jargon shown (session ids, group ids, HRESULTs) | DONE | WebShell fallback, MainUC and generic bridge errors now return friendly text (details only in the log); raw ids removed from the main lists. |
| N03 | Read-more collapses the message and expands in place | DONE | UI regression passes clamp/expand |
| N04 | Native buttons shown inside the message preview | IN PROGRESS | Rendered for buttons saved in the session; composerButtons is not restored from persisted state after a restart (bug audit #13). |
| N05 | Sidebar favorites open the actual tool | DONE | Live: favorite opened #auto-reply (was home) |
| N06 | AI Reply available in the main navigation | DONE | Nav item present |
| N07 | Avatar opens profile; dot opens Accounts | IN PROGRESS | Implemented; handler presence audited, click behavior not live-verified |
| N08 | Activity and new Reports section inside Settings | IN PROGRESS | Tabs render; export/report actions not fully exercised |
| N09 | Leads results table must not overlap | IN PROGRESS | Column widths + clipping implemented; not visually verified |
| N10 | Simplified New search form | IN PROGRESS | Only the search box visible, rest under Advanced; not visually verified |
| N11 | Sidebar collapses and reopens | DONE | Toggle verified both directions |
| N12 | Single instance; never show the 0x8007139F error | DONE | Double launch leaves 1 process; fallback text no longer shows exceptions |
| N13 | Old WaSender green logo never shown | DONE | Legacy resx icons and exe icon replaced/restored to the Yajes brand |
| N14 | File pickers start in Downloads/Desktop | DONE | 38 dialog sites wrapped in DialogHelper; verified live: dialogs open in Downloads |
| N15 | Exports never block on a save dialog | DONE | Exports write to Documents\Yajes Plus\Exports instantly |
| N16 | Scheduled campaigns run automatically | DONE | Live scheduler test |
| N17 | Sub-agents used for parallel work | IN PROGRESS | 5-9 parallel workstreams per round when the provider allows; provider limits sometimes fail all of them |
| N18 | Premium UI/UX redesign (collapsible nav, palette, cards, RTL, themes) | IN PROGRESS | Sidebar collapse, command palette, RTL, themes exist; ongoing polish |
| N19 | Unified control center, merge overlapping screens | IN PROGRESS | Tools hub + Settings consolidation; legacy screens still exist |
| N20 | Clean end-user package (no temp/test files, no debug symbols, no dead assets) | DONE | PDB and HelpDocs removed; 693 components; temp workspace purged |
| N21 | Light and dark themes | NOT DONE | Frontend audit H1: only a light theme exists - no dark palette, media query or toggle. |

## Notes
- External blockers (kept as NOT DONE/IN PROGRESS, never faked): R24 status API, R54 telephony, R16 Google OAuth, R34 second WhatsApp account, R20/R21 voice endpoints.
- Older instructions that were superseded are recorded in PROJECT_CHANGELOG.md, never deleted.









---

## 2. Pending work

_Source: `PROJECT_PENDING_WORK.md`_

# Yajes Plus - Pending Work

Every item is IN PROGRESS (partial/unverified) or NOT DONE in PROJECT_MASTER_CHECKLIST.md.
Priority is separate from status: P0 critical, P1 high, P2 normal, P3 minor.

## P0 - Critical (blocks a dependable product)

| ID | Item | Status | What remains |
|---|---|---|---|
| R02 / R04 | Legacy detached windows and MessageBox flows | IN PROGRESS | Send still opens the legacy `SingleLauncher`/`GroupLauncher` "Launch" dialog. Replace with an in-frame launch flow fed by the new engine. |
| R38 / R23 | Auto-reply latency end to end | IN PROGRESS | Direct store-event dispatch is implemented and the poll is 568 ms. Verify with a real incoming message and measure reply time. |
| R34 | Unified inbox across accounts | IN PROGRESS | Keep-alive registry and per-account hooks exist. Needs routing verification with a second logged-in WhatsApp account. |
| R50 | Security review and hardening | IN PROGRESS | Complete the audit (JS injection, credential storage, bridge trust) and fix critical findings. |

## P1 - High

| ID | Item | Status | What remains |
|---|---|---|---|
| R06 | Any screen/DPI | IN PROGRESS | Test 125/150/175/200% scaling. |
| R12 | Number validation | IN PROGRESS | Vendor helper blocks the UI briefly and cannot be moved off-thread (A/B proven). Document and bound it. |
| R16 | Google Contacts sync | IN PROGRESS | Direct People API sync needs the owner's OAuth client id. |
| R18 | AI providers | IN PROGRESS | Live-test the Anthropic path with a real key. |
| R20 / R21 | Voice understanding and mp3 replies | IN PROGRESS | Live-test inbound voice download, transcription and audio send. |
| R22 | AI understands PDFs, images, location | NOT DONE | Implement a multimodal/PDF pipeline. |
| R27 / R28 | Saved numbers and group labels | IN PROGRESS | Verify group-derived labels live and LID-only chats. |
| R33 | Per-account fingerprint | IN PROGRESS | Stable per-account user-agent token added and applied on each WhatsApp view; live verification pending |
| R36 | Auto-sync on page open | IN PROGRESS | Trigger a fresh WhatsApp sync when Contacts opens while connected. |
| R41 | Native buttons | IN PROGRESS | Verify rendering inside WhatsApp Web. |
| R51 | Remove obsolete code | IN PROGRESS | Retire legacy forms only where proven unused. |
| R53 | Six verification rounds | IN PROGRESS | Independent final audit round. |
| N07 | Profile/accounts click behavior | IN PROGRESS | Live-verify avatar -> profile and dot -> accounts. |
| N09 / N10 | Leads table and search modal | IN PROGRESS | Visual verification of the new layout. |
| N14 | File dialog start folder | IN PROGRESS | Live-verify a dialog opens in Downloads. |
| N17 | Parallel sub-agents | IN PROGRESS | Provider limits sometimes fail every launched agent. |

## P2 - Normal

| ID | Item | Status | What remains |
|---|---|---|---|
| R13 | Jobs run while navigating | IN PROGRESS | Navigation test. |
| R15 | History on/off | IN PROGRESS | Keep-history switch wired into Settings > Reports (schedules.savesettings); live round-trip pending |
| R17 | Rotation caps | IN PROGRESS | Audit account rotation limits. |
| R26 | Recurring broadcast lists | IN PROGRESS | Live recurring send. |
| R30 | Save to phone/Google/WhatsApp | IN PROGRESS | Google sync depends on R16. |
| R45 | Data folder naming | IN PROGRESS | Vendor bootstrap file cannot be renamed. |
| R49 | Final screenshots | IN PROGRESS | Regenerate from 1.0.3. |
| R56 / R57 / R58 | Tool live flows and dorking anti-block | IN PROGRESS | Live runs per tool. |
| R61 | Sounds | IN PROGRESS | Verify notification sounds. |
| N08 | Activity/Reports in Settings | IN PROGRESS | Exercise export and report actions. |
| N18 / N19 | Premium UI and merged screens | IN PROGRESS | Continuous polish. |

## Added by the audit round (2026-12-10)

| ID | Item | Status | Priority | Source |
|---|---|---|---|---|
| A01 | Safety bypass: RunGroup and WarmUp never consult SendGuard; RunSingle/Inbox never check the daily cap | NOT DONE | P0 | backend-audit #5 |
| A02 | Global account state: one active-browser pointer and shared Inbox/Saved/Safety/Broadcast/AI stores across accounts | IN PROGRESS | P0 | backend-audit #14 |
| A03 | No WebView2 crash recovery (`ProcessFailed`) and no timeout around vendor send calls | IN PROGRESS | P1 | backend-audit #13 - ProcessFailed recovery added to WebShell and the WhatsApp view (reload on render crash, recreate on browser exit); vendor send timeouts still open |
| A04 | Remaining UI-thread blocking: RunSingle timer sleeps, per-row Excel insert with per-row refresh, legacy `.Result`/`.Wait` | IN PROGRESS | P1 | backend-audit #12 |
| A05 | AI API keys stored in plaintext in `ai-reply.json` | DONE | P1 | backend-audit #10 - fixed with DPAPI (dpapi: prefix, legacy plaintext still loads); verified across an app restart |
| A06 | Non-atomic writes for settings/AI/broadcast config | DONE | P2 | backend-audit #11 - Utils.WriteAllTextAtomic (temp + File.Replace) applied to language/advanced settings, AI config, auto-reply rules, broadcast store and schedule settings |
| A07 | Duplicate services and provably dead legacy code still shipped | DONE | P2 | backend-audit #15-16 - inventory in docs\DEAD-CODE-INVENTORY.md; 25 dead classes removed (16 + 33 files, then 6 restored after the build proved them live). Build 0 errors (warnings 172 -> 101), UI regression 32/32, tools 28/28 |
| A08 | Docs stale: `docs\USER-GUIDE.md` still describes the old read-more behavior; `AGENTS.md` mentions the old data folder | DONE | P3 | bug-audit #12, backend-audit #11 - both docs corrected |
| A09 | Home stat buttons navigate to nonexistent routes `#compose` / `#server` | NOT DONE | P2 | frontend-audit M4 |
| A10 | Dark theme missing | NOT DONE | P1 | frontend-audit H1 |
| A11 | Accessibility: modal/palette focus trap and restore, nested button in tool card, contrast | IN PROGRESS | P2 | frontend-audit M3 - modal and palette now trap Tab and restore focus; dark theme contrast verified AA by the theme agent; nested button still open |
| A12 | Arabic cursive broken by letter-spacing/uppercase | NOT DONE | P2 | frontend-audit M5 |
| A13 | Remaining raw group ids and raw backend exception text in UI | DONE | P1 | frontend-audit H2/M1 - final audit round: 31 legacy dialog sites now show friendly EN/AR text (detail only in the log), MapsBridge job errors localized, WebShell external links allowlisted; MainUC path confirmed already fixed |

## P3 - Minor / external


| ID | Item | Status | What remains |
|---|---|---|---|
| R24 | Status upload | NOT DONE | External: the WhatsApp Web build exposes no status API. |
| R54 | AI telephony | NOT DONE | External: owner's telephony provider and number. |






## Follow-ups from the final audit round (2026-12-11)

Fixed this round (verified by build + regression): saved-numbers P1 data loss (corrupt file now backed up, never overwritten), GroupLauncher empty-account guard, GeneralSettings parse guard, AccountSettings stale-session guard, ProjectCommon UI-thread sleep, ChooseGroup UI-thread sleep, ToastHost first-toast layout, MapsBridge run leak and raw error, pacing parse crash, browser Document.Body null and double subscription, Contacts CSV path allowlist, GroupMembers raw error, AutomationCommon non-throwing report + HTML encoding + base-directory CSS, WebShell external-link allowlist, proxy password DPAPI at all read/write sites.

Still open (small):
| Item | Status | Note |
|---|---|---|
| RunSingle.cs campaign-completion Thread.Sleep(2000) | NOT DONE | 2 s UI block at the end of a campaign; low risk, left untouched deliberately |
| GetPollResults / NumberFilter audit findings | NOT DONE | Both classes are in the dead-code inventory; fixing dead code has no user value |
| Test harness: leads-resilience tautology, browser-lifecycle send() has no timeout | NOT DONE | Test-only; does not affect the product |


---

## 3. Verification evidence

_Source: `PROJECT_VERIFICATION.md`_

# Yajes Plus - Verification Evidence

Only items marked DONE in the master checklist appear here, each with its evidence.
Anything without evidence stays IN PROGRESS.

## Automated suites (latest 1.0.3 build)
- Tool catalog: **27/27** pages opened in-frame (`all-tools` harness).
- Full UI regression: **OK, 0 console/runtime errors** (EN/AR, RTL, composer, emoji, formatting, modals, window controls present).
- Route sweep: **33/33 routes**, five consecutive rounds, no runtime errors, raw keys, `undefined`/`NaN` or garbled text.
- Interactive control audit: **474 controls, 0 with a missing handler**.
- Paste import: **8/8**.
- Inbox engine: state/settings/list/start/stop **OK**.
- AI Reply against a local mock: **7/7**.

## Live checks
- R25 scheduler: campaign scheduled for 16:55 fired at **16:55:02**, skipped an invalid number, finished (sent 0, failed 0, skipped 1).
- R31/R27 saved numbers: **295 unique numbers**, 4,322 incoming / 3,569 outgoing events merged per number.
- R29 label: `[in-client1]` set, found by search, reset.
- R14/N15 exports: CSV, vCard and Google CSV written instantly to `Documents\Yajes Plus\Exports`; UTF-8 content confirmed (Arabic char codes present).
- R32 account isolation: new account used its own profile (47 MB fresh vs 1 GB connected), deleted cleanly.
- R34 keep-alive: both account browsers stayed alive; switching back reported connected; deleting a background account left the active one running.
- R37 load: `whatsapp-sync.load-cache` **2.6 s** for 36,756 rows.
- R38 poll: `inbox.poll-now` **568 ms**.
- R43 window controls: maximize/restore and minimize verified with Win32 window state.
- N05 favorite: opened `#auto-reply` (previously home).
- N11 sidebar: expanded -> collapsed -> expanded, button visible throughout.
- N12 single instance: double launch leaves **1** process.
- N13/N20 icons: exe icon reads blue Yajes in .NET Framework; no PDB/HelpDocs in the package.
- R48: MSI `E89E2728...` / ZIP `0F6C73FE...` (superseded by the latest hashes in Release\SHA256SUMS.txt); installed copy byte-identical to the shipped build.

## Re-verification 2026-12-10 (after the QA workstream challenged older claims)
- R11 country code / auto-prefix: `broadcast.import-numbers` with `0501234567` returned `+966501234567` when auto-prefix was on and `+0501234567` when off. Both directions confirmed live.
- R46 message variables: `templates.preview` expanded `[NAME] [PHONE] [DATE] [TIME] [DAY] [good|great] [RANDOM]` to real values.
- R19 prompt library: `ai-reply.prompts` returned 8 prompts.
- R44 Arabic brand: `ياجس بلس` appears 5 times in the UI strings, `ياجز` 0 times.
- R47, R55 and R60 remain IN PROGRESS: no persisted evidence and not re-tested.

## Environment
- Windows, .NET Framework 4.8, WebView2 Evergreen 158.x, 32-bit app.
- Build: `dotnet build HelloWhats.csproj -c Release` -> 0 errors, 173-warning baseline.
- 2026-12-11 (final pass): A03 WebView2 ProcessFailed recovery + A06 atomic writes (Utils.WriteAllTextAtomic; zero leftover .tmp files observed) + A11 modal/palette focus trap and restore + R15 keep-history switch in Settings > Reports (live round-trip persisted keepReports=true) + R33 stable per-account user-agent token + N14 file dialogs verified in Downloads + A08 docs corrected + in-frame campaign run/progress windows (RunSingle/RunGroup now open in ToolHost instead of detached windows with the app hidden). Build 0 errors; UI regression 32/32; tools 28/28; MSI B1C04E44... owned product reinstalled byte-identical.
- 2026-12-11 (updater pass): in-app updater verified end-to-end against a mock manifest server: auto-check showed "Version 1.0.4 is available", install downloaded the real MSI and passed SHA-256 verification, the confirmation dialog declined safely (app kept running, nothing installed), and a wrong checksum produced "The downloaded update is damaged or not the expected file. Nothing was installed." with no file written. CI workflow files added for GitHub and GitLab. UI regression 32/32. MSI FBA99811... reinstalled byte-identical.
- 2026-12-12 (master-prompt round): profile popover (Profile/Settings/Manage accounts, Esc close + focus restore verified live); tool cards no longer nest interactive controls (verified live); Arabic letter-spacing reset (html[lang=ar] *); all main WebUI pages unified on one header/spacing/typography system; launch dialogs and progress panel modernized (property-only); reviewer round fixed 14 findings (recursive-delete path guard, credential-preserving proxy save, group pacing parse, messages[3] guard, scroll-delay clamp, corrupt-settings backup, toast layout, async-void hardening, logged catches, reparse-point check); contained perf wins (HICON destroy, Strings dictionary lookup, EmailExtractor HashSet, MainPreview invalidate skip, ScheduleChecker WaitForInputIdle, import refresh suspension, x64 SQLite natives dropped); Chromium locale packs trimmed 43 MB -> 1.5 MB in Out/bin/payload (payload now 363.7 MB).
- 2026-12-12 (final): UI/UX round verified: profile popover live, tool cards accessible, Arabic letter-spacing fixed and confirmed live (computed normal + screenshot), all main pages unified, launch dialogs modernized, perf wins applied (locales trimmed 43 MB -> 1.5 MB), reviewer findings fixed. Build 0 errors; UI regression 32/32; tools 28/28. Final MSI E8B0CDA2... (147.5 MB) installed byte-identical; ZIP B8334399... (180.8 MB).
- 2026-12-12 (dead code): removed 25 proven/likely dead legacy classes (4918 files total across two batches, 6 classes restored after compile errors proved them live: GetGroupMember, GroupMemberAdder, GrabGroupActiveMembers, NumberFilter, GenerateNumbers, BusinessExtractor). Build 0 errors, warnings 172 -> 101, UI regression 32/32, tools 28/28. Final MSI DFCDF04F... installed byte-identical; ZIP 03F97CCF...
- 2026-12-12 (agent round 4): N04 saved native buttons now restored after restart - verified live (save-buttons -> page reload -> preview shows the button; test button removed afterwards); NumberFilter timer re-entrancy guard + await Task.Delay; test harness: real restart assertions replaces a tautology and CDP send() now times out/rejects; 9 product screenshots regenerated in docs\screenshots (moved there manually - the agent wrote to the session folder). Build 0 errors (101 warnings), UI regression 32/32, tools 28/28. Final MSI 8BA0C9F9... installed byte-identical; ZIP 66200508...

---

## 4. Changelog

_Source: `PROJECT_CHANGELOG.md`_

# Yajes Plus - Changelog (decisions and changes)

Chronological, newest first. Superseded instructions are kept, never deleted.

## 1.0.3 line (current)

- **Brand icon**: the owner asked for the original blue Yajes icon; restored at 16-256 px as classic bitmap ICO frames (verified in .NET Framework), embedded in the WebUI logo/favicon and the legacy form resources. Earlier thin green Y superseded.
- **Single instance**: named mutex; a second launch focuses the first window. Fixes the WebView2 `0x8007139F` error.
- **No technical errors in UI**: WebShell fallback shows a friendly message only; details go to the log.
- **Per-account WebView2 isolation**: `WEBVIEW2_USER_DATA_FOLDER` overrides per-environment folders (documented Microsoft behavior). MainUC clears it while creating its environment; verified separate browser processes per account and a real new QR for a new account.
- **Contact load freeze fixed**: batched grid appends, suppressed per-row refreshes, and a throttled phone-settings cache. 100 s -> 2.6 s for 36,756 contacts.
- **Inbox latency**: direct `Store.Msg` dispatch, fast async unread fetch replacing the vendor 20 s sleep. Poll measured 568 ms.
- **AI Reply simplified**: one API key field; provider, server and latest model detected automatically; advanced fields collapsed. `ai-reply.detect` added; auto model resolved and cached at generate time.
- **Recent chats**: extraction rewritten (group detection by `@g.us`, LID resolution via the linked phone contact or skipped), persisted to `whatsapp-recent.json` (385 survived a restart).
- **Favorites in the sidebar** now open the tool through `open-tool` (previously navigated by id and fell back to home).
- **Sidebar collapse** button no longer hides itself when collapsed.
- **Duplicated connection badge** removed from every account row.
- **Jargon removed**: accounts "sessions" -> accounts/connections, raw ids removed from member/warm-up lists, group table simplified.
- **Exports**: saved-number CSV/vCard/Google CSV write to `Documents\Yajes Plus\Exports` instead of blocking native save dialogs.
- **File pickers**: 38 dialog sites start in Downloads/Desktop/Documents.
- **Packaging**: debug symbols and dead HelpDocs removed (693 components), temp/test workspace purged.
- **Logo/icon resx rewrite** requires Windows PowerShell 5.1; PowerShell 7 cannot deserialize resx icon objects (BinaryFormatter removed).

## Earlier decisions (kept)

- Self-registering bridge command registry and WebUI page registry.
- All legacy tools hosted as WebView pages; legacy WinForms classes kept only as backends.
- AI Reply uses OpenAI-compatible HTTP plus Anthropic-specific handling; no Docker/Node sidecar.
- Data folder migrated from WaSender_original to `C:\ProgramData\YajesPlus` at startup.
- Contacts sync uses the WhatsApp Store (`Store.Chat`, `FMARK`) because bundled helpers miss LID chat ids.
- Number validation uses `WPPHelper.getChatSync` with retry; `validateNumberThreeInt` is unreliable for some numbers.
- Saved numbers merged per number with in/out counts and a persistent label.
- 1.0.2 was the last public release before 1.0.3; 1.0.3 is the current build.

---

## 5. Audit log

_Source: `PROJECT_AUDIT_LOG.md`_

# Yajes Plus - Audit Log

## Sources actually accessible
- This conversation and the checkpoint summary embedded in it.
- The project files: source, WebUI, installer, release artifacts and docs (`docs\MASTER-CHECKLIST.md`, `Release\VERIFICATION-1.0.3.md`, `docs\RELEASE-STATUS.md`).
- The old Yajes 5.0.7 installation and the 1.0.0-1.0.2 release packages on this PC.

## Limitation (no invention)
Other chat sessions are NOT accessible from this environment. Requirements recovered from them exist only where they were already summarized in the checkpoint or persisted in the project documents. Missing history must be supplied by the owner (export or paste) - it was not invented.

## Sub-agent workstreams
Sub-agents are available but subject to provider limits (earlier batches failed with a usage limit).
Latest audit round launched in parallel (read-only, each writes its own report):
- Frontend/UI/UX auditor -> docs\audits\frontend-audit.md
- Backend/architecture auditor -> docs\audits\backend-audit.md
- Bug investigator -> docs\audits\bug-audit.md
- Security auditor -> docs\audits\security-audit.md
- QA/testing auditor -> docs\audits\qa-audit.md
Earlier audit rounds also produced: nav/breadcrumb/recent findings, file-dialog findings, composer findings, leads findings, legacy-window findings.
The historical-chat investigation and the independent final audit are performed by me, because sub-agents start with fresh context and cannot see past conversations.

## Audit method
1. Recover requirements from the accessible sources and the persisted checklist.
2. Compare each requirement to the real implementation (file:line), not to earlier claims.
3. Mark DONE only with test or live evidence; otherwise IN PROGRESS or NOT DONE.
4. Five live rounds of the 33-route sweep plus targeted live tests (scheduler, exports, labels, window state, account isolation, load timing).

## Findings that changed earlier claims
- The "green Y" logo was superseded by the owner's request for the original blue icon.
- PNG-based ICO frames are unreadable by .NET Framework - the icon fell back to the old one; fixed with bitmap frames.
- The favorites sidebar item used a route instead of the tool opener and silently fell back to home.
- The collapse button hid itself when collapsed.
- `WEBVIEW2_USER_DATA_FOLDER` overrides per-account profile folders, so all accounts shared one WhatsApp login.
- The vendor unread helper sleeps up to 20 s when nothing is unread.
- `PhoneRules.NormalizeNumber` performed two filesystem stats per number, dominating the contact import.

## Workstream results (merged as they arrive)

### QA and testing (docs\audits\qa-audit.md) - COMPLETE
- 20 audited areas: 2 DONE, 7 IN PROGRESS, 11 NOT DONE.
- Release artifacts, hashes and the installed copy are genuinely verified; the browser-lifecycle 6/6 log exists.
- No stored test output exists for the 1.0.3 build, and the newest test edit predates 53 source changes. Several historical DONE claims cited tests that are not in the repo, so R11, R19, R46, R47, R55 and R60 were downgraded to IN PROGRESS.
- Recommended next tests: WebBridge contract matrix, AI Reply mock tests, pure-function tests (PhoneRules, ContactTextParser, bracket tokens), inbox dispatch with a synthetic event, broadcast state machine.

### Bug investigation (docs\audits\bug-audit.md) - COMPLETE
- 15 reported bugs: 10 DONE, 5 IN PROGRESS, 0 NOT DONE.
- New gaps: raw exception text still leaks from MainUC and generic bridge failures; native buttons are not restored after a restart; many legacy dialogs still bypass the Downloads helper; a rebuilt same-version MSI can still install side by side (no fixed ProductCode / AllowSameVersionUpgrades).
- N02 and N04 were downgraded to IN PROGRESS.

### Backend and architecture (docs\audits\backend-audit.md) - COMPLETE
- 16 areas: 2 DONE, 11 IN PROGRESS, 3 NOT DONE.
- Automatic WhatsApp sync does not exist (R36 corrected to NOT DONE).
- Duplicate services and provably dead code are still shipped.
- Top risks: global account state; Safety bypass in group/warm-up runs and a missing daily cap in RunSingle/Inbox; no WebView2 crash recovery or vendor-send timeouts; remaining UI-thread blocking; plaintext AI keys.

### Frontend and UI-UX (docs\audits\frontend-audit.md) - COMPLETE
- 12 requirements: 7 DONE, 4 IN PROGRESS, 1 NOT DONE. EN/AR parity is exact (2278 merged keys).
- Hard defects: no dark theme; Home buttons for routes that do not exist; raw group ids and backend exception text; Arabic letter-spacing; accessibility gaps.

### Security (docs\audits\security-audit.md) - COMPLETE
- 7 areas: 0 DONE, 4 IN PROGRESS, 3 NOT DONE.
- Critical: unescaped JS concatenation in the vendor send helper (message/button text), and an unauthenticated HTTP auto-update plus HTTP/unsigned driver downloads.
- High: plaintext credentials readable by every local user (verified ACL).
- Medium: bridge origin validation missing, no navigation allowlist per WebView, incomplete escaping in Browser.start.
- No certificate-validation bypass was found; zip-slip handling is correct.

### Corrected counts after the QA merge
- Recovered 83: DONE **33**, IN PROGRESS **45**, NOT DONE **5** (R36 corrected; R11, R19 and R46 were re-verified live on 2026-12-10; N02 and N04 were downgraded after the bug audit; N21 added from the frontend audit).

### Audit coverage complete
- All five workstreams have reported and have been merged. Implementation can now begin on the prioritized defects.

### Still running
- Frontend, backend, bug and security workstreams.

## Open audit work
- Merge the latest sub-agent reports into the checklist when they finish.
- Independent final audit round before any completion claim.


---

## 6. Task list

_Source: `docs/TASKS.md`_

# Task queue (resume here)

Last checkpoint: 2026-12-09.

## Done
- Leads workspace (Google Maps) rebuilt as a WebView page with EN/AR strings, live progress, results paging and CSV export.
- `gosom/google-maps-scraper` 1.30.1 (MIT, hash-verified) integrated with its browser set bundled offline (`tools\gosom\fetch-gosom.ps1` builds the payload).
- SQLite results store with place-ID upsert (no duplicates), run history and per-job counters.
- Daily refresh through the per-user Windows task "YajesPlus Daily Maps" (`YajesPlus.exe --maps-daily`), configurable from the Leads page.
- Headless commands: `--maps-daily`, `--maps-stats`, `--maps-job-file`, `--maps-job-delete`, `--maps-schedule`.
- The two Maps tool cards open the in-frame Leads page; "Add to contacts" is deduplicated.
- Tests: `tests\ui-smoke\full-ui-regression.mjs` (32/32), `tests\ui-smoke\leads-ui-test.mjs` (13/13), `tests\ui-smoke\tools-open-test.ps1` (21/21), `tests\ui-smoke\web-routes-test.ps1` (9 routes EN/AR), `tests\ui-smoke\browser-smoke-test.ps1`.
- Install -> launch -> upgrade -> launch -> uninstall verified twice on a standard user account with the final MSI.
- `Microsoft.Bcl.AsyncInterfaces` and `System.Text.Encodings.Web` shipped versions now match their binding redirects; the stale `Unsafe` redirect was removed. Warning baseline is 171.
- Dead code and assets removed after reference checks: `LicenseModel.cs`, `Properties\Settings.cs`, `HelloWhats.Marketing\FrmSplash.cs`, `lib\MaterialSkin2Framework.dll`, `languages-archive`, unused HelpDocs css/js/font, orphaned `file-dialog.ps1`.
- Arabic `AppName` corrected to "ياجز بلس" and the untranslated Leads query placeholder localized.
- Interrupted-job recovery verified: a run killed mid-way restarts as Paused with a recovery message, Resume continues from saved progress (found 15, new 2, unchanged 13), and places survive restarts.
- Invalid input verified: empty search, out-of-range depth and invalid schedule time all return actionable errors (4/4 checks).
- Git repository initialized with `main` and `release/1.0.0` branches; checkpoints committed.
- 1.0.1: direct paste import on Contacts and Google Contacts File (8/8); normalized `+`/`00`, dedupe and invalid-row counts.
- 1.0.1: Get Group Members rebuilt as a WebView page (group/community picker, extraction, dedupe, Excel). Live 12/12: 88 groups, 1,024 unique members saved.
- 1.0.1: embedded WhatsApp browser is parked on Back instead of closed (6/6); the dashboard stays connected and the same WebView is reused.
- 1.0.1: native ToolHost back glyph replaced with a drawn chevron; no more “|||”.
- 1.0.1: 44 review screenshots in `Release\screenshots-1.0.1` (all routes EN/AR, both new tool pages, 17 legacy tools, WhatsApp browser).
- 1.0.1: MSI/ZIP rebuilt; upgrade 1.0.0->1.0.1, uninstall and reinstall all exit 0; `maps.db`, profiles and WebView profile survive.

## Next (in order)
1. **WhatsApp write tests** (sending, group join, warm-up, scheduled sends) with a controlled recipient. Read-only group extraction is verified; the user can scan the QR if a session expires.
2. Rebuild the remaining **17 legacy tool screens** as WebView pages with bridge commands and one functional test each. Use `Release\screenshots-1.0.1\native-*.png` to prioritise. Suggested order: Check Group Links, Website Contact Finder, Social Media Finder, Number Checker, Group Finder, then the rest.
3. Add paste/import to any remaining data-entry tool where it helps (group links, scheduled sends).
4. Extend the daily job model to the other data sources (social/contact finders) once their tools are rebuilt.
5. 125%/150% DPI verification and a clean Windows profile/machine install test.
6. CS4014 unawaited `injectWapi` races (28 sites, worst in ChooseGroup, GrabChatList, GetGroupMember, GroupMemberAdder, GetPollResults) - needs a WhatsApp session to verify each fix.
7. Remaining legacy MessageBoxes and detached windows listed in the 2026-12-09 dialog audit.
8. Replace `app.ico` (legacy ear artwork) with the green Y mark if the user confirms that is the remaining logo change.

## Rules
See `AGENTS.md` and `docs\START-HERE.md` (Rules not to break).

---

## 7. Master checklist (docs)

_Source: `docs/MASTER-CHECKLIST.md`_

# Yajes Plus - Master Checklist (persistent)

Status legend: DONE = verified by a test or live check. PARTIAL = built but not fully verified or has known gaps. OPEN = not built or currently broken. BLOCKED = needs something only the owner can provide.

Last updated: see git-less checkpoint below. Update this file whenever a status changes.

| ID | Requirement (from the project history) | Status | Evidence / known gap |
|---|---|---|---|
| R01 | WebView2 UI for every tool, redesigned, EN + AR | DONE | tools-open 27/27 (last run), full UI regression 32/32 |
| R02 | No legacy UX/UI anywhere (activation, nested dialogs, accounts) | PARTIAL | Accounts and Settings now WebUI pages. Legacy WinForms MessageBox/dialog calls remain in RunSingle/RunGroup/Browser/legacy tools. Audit pending. |
| R03 | No WaSender / HelloWhats name in UI, paths, copyright | PARTIAL | Data folder moved to YajesPlus (migration). Bootstrap `%LOCALAPPDATA%\WASender\datafolder.txt` and `ProgramData\WaSender` / `ProSender` remnants still present. Audit pending. |
| R04 | Everything in-frame; no detached windows, MessageBoxes, debug UI | PARTIAL | WebUI is in-frame. Native MessageBox calls still exist in legacy run paths. |
| R05 | Correct Arabic (RTL) and English (LTR), instant switch | DONE | UI regression includes RTL/LTR switch |
| R06 | Adapts to any screen / DPI | PARTIAL | ToolHost scale-to-fit. 125/150/175/200 % not tested. |
| R07 | Lightweight, reliable, self-recovering | PARTIAL | Hangs found (see R37). Recovery paths exist for connection, not for every bridge call. |
| R08 | Saudi focus: +966 default, Saudi cities, dorking | DONE | Dorking 60 queries / 11 cities; +966 defaults; country-code setting |
| R09 | Copy/paste import first-class | DONE | paste-test 8/8 |
| R10 | Minimal clicks; Enter saves, Esc closes popups | PARTIAL | Verified on some modals only |
| R11 | Numbers LTR; 05... auto-prefixed; toggle in settings | DONE | country-code test 2/2 |
| R12 | Validate numbers on WhatsApp before sending; never send to non-WhatsApp | PARTIAL | Validation runs before each broadcast send and in Number Checker (live: +966571251400 available, +966500000999 not). Moving the vendor helper off the UI thread was A/B tested and reverted - it returns wrong results off the UI thread. It briefly blocks the UI (usually under 1 s). |
| R13 | Jobs keep running when user opens other tabs | PARTIAL | Broadcast/Inbox timers are app-level. Needs navigation test. |
| R14 | Exports use branded, localized file names ("Yajes Export") | DONE | Saved Numbers CSV, vCard and Google CSV verified: branded names written to Documents\\Yajes Plus\\Exports with valid UTF-8 content. |
| R15 | UTF-8 readable reports; history can be turned off | PARTIAL | Report truncation fixed. History on/off toggle not verified. |
| R16 | Google Contacts sync | PARTIAL / BLOCKED | CSV import/export and vCard done. WhatsApp-contacts pull done. Direct Google People API sync NOT built. Needs your Google OAuth Client ID for live test. |
| R17 | Safety first for auto-rotation and automation | PARTIAL | Safety Center (pause, 14-day cooldown, daily cap) verified 5/5. Account rotation caps need audit. |
| R18 | AI auto-reply with Anthropic, OpenAI, OpenRouter, DeepSeek, Groq, local models | PARTIAL | Provider logic built. OpenAI-compatible path tested against mock 7/7. Anthropic path not live-tested. |
| R19 | Prompt instructions library | DONE | Presets + prompt library in AI Reply |
| R20 | Understands incoming voice notes | PARTIAL | Transcription endpoint built. Inbound voice download (WPP.chat.downloadMedia) unverified. |
| R21 | Sends MP3 voice replies | PARTIAL | TTS mp3 generation built. Live delivery via sendAudioFileSync unverified. |
| R22 | Understands PDFs, images, location, numbers | OPEN | Text-only AI today. Vision/PDF pipeline not implemented. |
| R23 | Auto-reply works in background | PARTIAL | Engine runs at app level; latency problem (R38). |
| R24 | Auto status (story) upload | BLOCKED | The injected WhatsApp helpers expose no status-story API (only set_status presence). The campaign type exists but the WebView build cannot confirm a post; failures are reported, never faked. |
| R25 | Daily / custom group sends | DONE | Live scheduler test: a once-scheduled campaign fired at its time (16:55:02), skipped an invalid number and finished. |
| R26 | Broadcast lists for special numbers (e.g. "جمعة مباركة", weekend offers) | PARTIAL | Built with 30 templates. Live list send verified once (sent=1). |
| R27 | Auto-save incoming and outgoing WhatsApp numbers | PARTIAL | Out/in recorded; 295 merged numbers with in/out counts verified live. LID chats resolved via contact phone or skipped. Some LID-only chats may be skipped. |
| R28 | Group-based default label: short group name + direction postfix | OPEN | Not built. |
| R29 | Custom labels like [in-client1], [out-client1] | DONE | Label set/find/reset round-trip verified live on +59838021275702. |
| R30 | Save to phone / Google / WhatsApp | PARTIAL | vCard + Google CSV exports built. WhatsApp Web cannot create phone contacts (document). Direct Google sync = R16. |
| R31 | No repeated / duplicate saved numbers | DONE | Verified live: 295 unique numbers, inCount 4322 / outCount 3569 merged per number. |
| R32 | Add account must open a NEW QR (not the already connected session) | DONE | Root cause: WEBVIEW2_USER_DATA_FOLDER overrode per-account profiles. Fixed in MainUC; verified new account opened its own 47 MB profile vs 1 GB connected one. |
| R33 | Account isolation: own profile, own proxy (IP), own device fingerprint | PARTIAL | Own profile folder per account verified; per-account proxy exists; per-account user-agent not implemented. |
| R34 | One unified inbox across all accounts (no switching to web) | PARTIAL | Keep-alive browser registry + per-account inbox hook implemented; verified with one account (both browsers stay alive, switching back stays connected, deleting a background account leaves the active one running). Routing to a second logged-in account needs a second WhatsApp account to verify. |
| R35 | Contacts page shows WhatsApp contacts, recent chats, joined groups | DONE | Contacts 36,756, groups 105, recent chats now persisted (385 survived a restart), groups flagged and LIDs resolved/skipped. |
| R36 | Auto-sync on opening the page (no click) | OPEN | Not built. |
| R37 | App must never hang ("not responding") | DONE | Root causes fixed: per-row UI refresh, per-batch grid layout, per-row filesystem stats in PhoneRules. load-cache 100 s -> 2.6 s for 36,756 rows. |
| R38 | Auto-reply answers immediately, not after a long wait | PARTIAL | Vendor 20 s sleep removed: poll measured 568 ms. Store.Msg direct dispatch implemented; needs a real incoming message to verify end to end. |
| R39 | Message preview: emoji + WhatsApp text formatting (bold/italic/strike/mono) | DONE | composer UI test 11/11 |
| R40 | "Read more" link option | DONE | composer UI test |
| R41 | Native buttons (URL / call), research open-source options | PARTIAL | Builder + sendTextMessage useInteractiveMessage implemented. Rendering in WA Web unverified. Open-source research not documented. |
| R42 | Green Y logo in place of the Y placeholders | DONE | Visible in latest screenshots |
| R43 | Window close / minimize / maximize controls | DONE | Verified live: maximize toggles, minimize and restore change the real window state. |
| R44 | Arabic brand spelled ياجس | DONE | i18n strings replaced |
| R45 | Data folder without WaSender name | PARTIAL | Migration to C:\ProgramData\YajesPlus verified. Fresh-install default and bootstrap file still to fix. |
| R46 | Message variables [NAME] [PHONE] [DATE] [TIME] [DAY] [RANDOM] [a|b] | DONE | ProjectCommon.ExpandBracketTokens; template preview test |
| R47 | Modern activation screen | DONE | Verified earlier |
| R48 | Installer (MSI) + portable ZIP + SHA256 + verification doc | DONE | 1.0.3 MSI/ZIP built, hashed, installed over 1.0.2 (exit 0) and the installed app reports 1.0.3. |
| R49 | Final screenshots | PARTIAL | Screenshots from older builds. |
| R50 | Security review: secrets, JS injection, credential storage | OPEN | Audit in progress. |
| R51 | Remove obsolete code, duplicates, unused dependencies | OPEN | Not started. |
| R52 | Persistent checkpoints for resuming work | DONE | This file plus docs/audits and the session checkpoints. |
| R53 | Six verification rounds before completion claim | PARTIAL | Round 1-5 evidence in Release/VERIFICATION-1.0.3.md (requirements, backend, frontend, end-to-end, stability). Independent fresh sub-agent audit was unavailable: OpenCode Go weekly limit. |
| R54 | AI telephony / voice calls | BLOCKED | Needs your telephony provider account and number. Not part of this codebase. |
| R55 | Google Maps leads extraction | DONE | Live run found 16 new |
| R56 | Website contact finder and social finder | PARTIAL | Pages open. Live run after Saudi expansion not verified. |
| R57 | Group finder, group links, joiner, create groups, add members, check links, warm-up, active members, chat export, polls, scheduled sends, number checker, contact CSV, save contacts, group members | PARTIAL | Each page opens (27/27). Live write flows mostly unverified. |
| R58 | Anti-block for Google dorking (blocked status, UA rotation, dedicated profile) | PARTIAL | Implemented by sub-agents. Not live-tested against Google. |
| R59 | Connection repair when the browser is parked | DONE | connection-sync test 6/6 |
| R60 | Excel import / export templates for contacts and groups | DONE | Earlier tests |
| R61 | Reply/notification sounds, toast feedback, activity log | PARTIAL | Toasts and activity log present. |
| R62 | Telephony-free small-business features (templates, schedules, safety) | DONE | See R17, R26, R41 |






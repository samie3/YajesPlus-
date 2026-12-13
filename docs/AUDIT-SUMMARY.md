# Yajes Plus - Audit Summary

Merged 2026-12-14 from `docs/audits/` (frontend, backend, security, bug and QA audits). Each section is the original audit unchanged.

---

# Frontend / UI-UX audit

Static inspection of index.html, app.js, i18n.js, styles.css and pages\*.js. Statuses: DONE / IN PROGRESS / NOT DONE only.

## Inventory
- 11 core pages + 23 tool modules = 34 addressable routes; 27 tools in the catalog.
- i18n: 666 base keys per language, 23 local dictionaries, 2278 merged keys; EN/AR parity exact (0 missing, 0 extra).

## Requirement status
| Requirement | Status | Evidence / gap |
|---|---|---|
| Premium modern UI | DONE | Design tokens, consistent components across 34 routes |
| Collapsible sidebar | DONE | Toggle persisted; verified live |
| Command palette | DONE | Ctrl+K opens/closes; Enter runs the first result |
| In-frame dialogs | DONE | Modal layer; no native confirm/alert/prompt |
| EN/AR instant switch | DONE | Full dictionary parity, RTL/LTR |
| Responsive layouts | DONE | Breakpoints at 1180/1000/720 |
| Accessibility | IN PROGRESS | No focus trap/restore in modals and palette; nested button in tool card; low-contrast subtle text; mobile sidebar still tabbable |
| Light/dark themes | NOT DONE | Light theme only - no dark palette, toggle or media query |
| No technical jargon | IN PROGRESS | Raw group ids in schedules and save-contacts, group-id fallbacks, raw backend exception text |
| Every button has a handler | DONE | 49/49 static actions and every page action map resolve |
| No broken pages | IN PROGRESS | All 34 routes render; Home has buttons for routes `#compose` and `#server` that do not exist; unknown hashes fall back to Home while the breadcrumb stays wrong |
| Consistent typography/spacing | IN PROGRESS | 161 inline styles, 20 injected style blocks, letter-spacing applied to Arabic |

## Findings
### High
- H1 Dark theme entirely absent (styles.css:23-58; no toggle in Settings).
- H2 Raw internal/group ids rendered as user text (schedules.js:239; save-contacts.js:506 "Reference" column; group-id fallbacks in app.js, active-members, add-members, warm-up, group-warm-up).

### Medium
- M1 Raw backend exception text forwarded (WaSenderForm.WebBridge.cs:112,130) and shown in Maps, number-checker, web-contacts, saved-numbers, schedules, add-members.
- M2 Hardcoded English aria-labels/tooltips that never switch to Arabic.
- M3 Accessibility gaps (focus management, nested button, contrast, keyboard navigation in the palette).
- M4 Invalid navigation targets and unvalidated routes.
- M5 Arabic cursive joining broken by letter-spacing/uppercase.
- M6 RTL arrow mirroring rule targets a class the icon helper never emits.

### Low
- Tools copy says 21 utilities while there are 27.
- Duplicate `settings.openFolder` key.
- Phone numbers in some tables lack `dir=ltr`.
- Deep link to a tool route is rejected on first load.
- Palette misses leads, ai-reply, contact-csv, group-members.
- 16 dead CSS selectors and 4 dead JS functions.
- English copy bug: "of {done} of {total} steps complete".
- Destructive confirm styled as primary/green.
- `formatPhone` re-appends JID suffixes.
- Arabic-Indic digits in safety.js while the app forces Latin digits.
- Table wrapper clips instead of scrolling.
- "Reset preferences" does not reset the sidebar state.

## Summary
- 12 requirements: 7 DONE, 4 IN PROGRESS, 1 NOT DONE.

---

# Backend and architecture audit

Read-only inspection. Statuses: DONE / IN PROGRESS / NOT DONE only.

## Area results

| # | Area | Status | Key findings |
|---|---|---|---|
| 1 | Shell, bridge, command routing | IN PROGRESS | JSON bridge with id/ok/error and async continuation, 23 tool prefixes, 27 catalog entries. No per-command timeout/cancellation; no bridge contract test. |
| 2 | Background jobs and navigation | IN PROGRESS | Inbox 5 s, hook 10 s, broadcast 30 s timers; ToolHost parks the WhatsApp browser so work survives navigation. No navigation regression test; only one parked form is tracked; no graceful drain on exit. |
| 3 | Inbox, auto-reply, AI reply | IN PROGRESS | Event-driven hook + fallback poll, dedupe, cooldown, quiet hours, AI voice paths. Send calls have no timeout; hook and poll can run concurrently; own-number cache and state are global. |
| 4 | Broadcast | IN PROGRESS | Persistent campaigns, resumable cursor, daily cap, per-target cooldown, validation, 5-minute pause. No send timeout or retry; rewrites the whole store per message on the UI context. |
| 5 | Safety | IN PROGRESS | Pause, cooldown, daily cap, ledger, atomic writes; wired into Broadcast and RunSingle and Inbox. RunGroup has zero SendGuard references; RunSingle/Inbox never check the daily cap; WarmUp bypasses; history is global; safety.json is read twice. |
| 6 | Saved numbers and labels | DONE | Merge by number with summed in/out counts, one label per number, exports. Limits: global store, single label, 20,000 cap silently drops new numbers. |
| 7 | Exports UTF-8 | DONE | No ANSI/code-page writer found; BOM varies but all valid UTF-8. |
| 8 | Automatic WhatsApp sync | NOT DONE | Sync is manual bridge commands only; no timer, connect-event or startup trigger. Google page auto-pulls once from the frontend only. |
| 9 | Other tool bridges | IN PROGRESS | Cancellation, dedupe, per-tool state, retries in Map/Group/Google paths. ScheduleChecker.exe source is absent; NumberChecker/GroupFinder run on the UI context; live WhatsApp writes unverified; no backend tests. |
| 10 | Vendor and integrations | IN PROGRESS | Per-account WebView2 and proxy; bundled ChromeDriver; AI HTTP with timeouts. Vendor DLLs are closed source; Selenium path remains though browserType is forced to 2; AI keys are plaintext. |
| 11 | Storage (SQLite + JSON) | IN PROGRESS | maps.db uses WAL, busy_timeout, parameters and transactions. Vendor db.db unverified; several settings/AI/broadcast writes are non-atomic; AGENTS.md still mentions the old data folder. |
| 12 | Threading and UI responsiveness | IN PROGRESS | Modern tools use Task.Run; remaining blockers: RunSingle timer sleeps and busy-wait, per-row Excel insert with per-row refresh, legacy .Result/.Wait, 5 s auto-reply sleep, 20 s license wait. No ConfigureAwait(false); no measured responsiveness test. |
| 13 | Errors, timeouts, retries, recovery | IN PROGRESS | Crash handlers, rotated crash log, per-error logs, retries in many tools. No CoreWebView2.ProcessFailed handler or auto-restart; no global vendor-send timeout; many swallowed catches; no log retention; no AI retry. |
| 14 | Per-account isolation | IN PROGRESS | Own WebView2 profile and proxy per account, profile GC. Still one global active-browser pointer and shared Inbox/Saved/Safety/Broadcast/AutoReply/AI stores; proxy change does not reopen the browser; no per-account user agent. |
| 15 | Redundant / duplicate implementations | NOT DONE | Duplicate auto-reply, group finder, number checker, Google contacts, Maps, scheduler and browser stacks; Safety double-read; web vs WinForms account/settings UIs. |
| 16 | Provably dead code | NOT DONE | CampaignStepper, AllSchedules, GMapExtractor/GmExtractorForm chain, NumberFilter, GoogleCSVGenerator, legacy WaAutoReplyForm entry loop - all still compiled and shipped. |

## Summary
- 16 areas: 2 DONE, 11 IN PROGRESS, 3 NOT DONE.
- Top risks: global account state; Safety bypasses in group/warm-up and missing daily cap in RunSingle/Inbox; no WebView2 crash recovery and no send timeouts; remaining UI-thread blocking; large duplicate/dead legacy surface.
- Vendor WASender DLLs are closed source, so send/inject behavior and db.db internals stay unverified.

---

# Security audit

Read-only review of the source plus static IL inspection of the shipped WPPHelper.dll. Statuses: DONE / IN PROGRESS / NOT DONE only.

## Top findings

1. **CRITICAL - JS injection into WhatsApp Web via WPPHelper.** The vendor builds JavaScript by concatenating message, button, title and footer text into template literals and single-quoted strings without escaping. Payload `${alert(document.domain)}` executes in the authenticated WhatsApp session. `[NAME]` substitution brings contact names from imported Excel/CSV to the same sink; AI replies reach it unescaped too. `ProjectCommon` strips only backticks. Sinks: RunSingle.cs:1079,1100; RunGroup.cs:630-644; Inbox.cs:968; Broadcast.cs:2367; WarmUp.cs:766.
2. **CRITICAL - Unauthenticated HTTP update and driver downloads.** The app checks `http://shivjagar.in/update.zip` on every main-form load and extracts it with no signature or hash check (WaSenderForm.cs:1115-1182). Drivers are fetched over HTTP or from a personal GitHub repo without integrity checks (GeneralSettings.cs:368-551).
3. **HIGH - Plaintext credentials readable by every local user.** AI/voice keys in `ai-reply.json`, proxy passwords in SQLite and the license token are plaintext. ProgramData ACL grants `BUILTIN\Users ReadAndExecute` (verified). WhatsApp profiles are under the same tree.
4. **MEDIUM - WebView/bridge trust boundaries not enforced.** WebShell forwards every web message without checking `e.Source` and does not guard frame navigation; MainUC has no navigation allowlist and the inbox hook parses messages from any page loaded there; Browser.UrlCheck is a no-op.
5. **MEDIUM - Incomplete escaping in Browser.start** (only `'` is escaped; a backslash payload breaks out).

## Requirement status
| Area | Status | Basis |
|---|---|---|
| JavaScript injection | NOT DONE | Proven unescaped concatenation in the vendor helper; only two safe patterns found (CheckLinks, Inbox media ids) |
| Credential storage | NOT DONE | Plaintext keys, proxy passwords, license token; world-readable ACL; no DPAPI/AES anywhere |
| Path handling | IN PROGRESS | Zip-slip fixed; attachment names sanitized; bridge still accepts page-supplied paths |
| Bridge trust | IN PROGRESS | Top-level allowlist and DevTools-off exist; origin checks and per-view restrictions do not |
| Outbound network | IN PROGRESS | No cert-validation bypass found; HTTP update/driver hosts; http fallback for AI URL; TLS 1.0/1.1 enabled |
| Logging of secrets | IN PROGRESS | Keys masked in state and redacted in errors; logs are plaintext; binary behavior unverified |
| Driver downloads | NOT DONE | No hash/signature verification |

## Recommended fixes (priority order)
1. Remove or harden the HTTP auto-update (signature/hash, HTTPS, or disable).
2. Escape all text passed into the vendor JS sinks for their exact context (backslash, backtick, `${`, quotes, newlines) or stop using the unsafe helpers.
3. Encrypt AI keys and proxy passwords with DPAPI (current user); tighten ACLs on the data folders.
4. Validate `e.Source` in the bridge, allowlist navigation per WebView, restrict the inbox hook to the WhatsApp origin.
5. Fix `Browser.start` escaping; add hash checks to driver provisioning; force HTTPS for AI base URLs; stop enabling TLS 1.0/1.1.

---

# Bug audit

Read-only audit of the owner's reported bugs against the current code. Statuses: DONE / IN PROGRESS / NOT DONE only.

| # | Bug | Status | Evidence / remains |
|---|---|---|---|
| 1 | App freezes while syncing many contacts | DONE | WhatsAppSync.cs: batched 500-row appends, grid hidden, refresh suspended; PhoneRules caches settings (2 s recheck). Mean 100 s -> 2.6 s for 36,756 rows. Vendor getMyContacts still briefly blocks. |
| 2 | Auto-reply takes a long time | IN PROGRESS | Direct Store.Msg dispatch (InboxHook.cs) and a 5 s fallback poll; vendor 20 s sleep gone, poll 568 ms. Real incoming-message timing still unverified. |
| 3 | Add account reopens the connected account | DONE | MainUC uses a per-account profile and clears WEBVIEW2_USER_DATA_FOLDER around CreateAsync; WebBridge creates a new GUID session. Live QR scan needs the owner. |
| 4 | Saved numbers duplicate in/out rows | DONE | SavedNumbers.cs merges by normalized number and sums in/out counts. |
| 5 | Recent chats shows 0 | DONE | Extraction, persistence (whatsapp-recent.json), load and UI push verified. LID-only chats without a linked phone are skipped. |
| 6 | Old WaSender branding/logo | DONE | Assembly metadata, WebUI, Strings.AppIcon and app.ico all Yajes; no visible WaSender literals in .cs. Vendor bootstrap path remains (R03). |
| 7 | Raw HRESULT errors shown | IN PROGRESS | Single instance + friendly WebShell fallback fixed. Still leaks: MainUC.cs:157-166 (Utils.showError with ex.Message) and WebBridge.cs:109-130 replies ex.Message for unexpected exceptions. |
| 8 | Sidebar cannot be expanded | DONE | Button stays visible when collapsed; toggling verified live. At <=1000 px the rail is forced and the button is hidden by the responsive rule. |
| 9 | Favorites open home | DONE | Favorites render data-action=open-tool; live verified. |
| 10 | Activity shows raw keys | DONE | Label map plus camelCase humanization. A pre-1.0.3 persisted unknown kind can still show raw in the text column. |
| 11 | File pickers start in the app folder | IN PROGRESS | DialogHelper sets Downloads -> Desktop -> Documents and 38 sites use it, but legacy code still calls shared dialogs directly (ContactGrabber, WebScrapper, GMapExtractor, GroupMemberAdder, NewUI and others). |
| 12 | Read-more appended a URL line | DONE | Preview clamps and expands in place; no "Read more:" string remains. docs\USER-GUIDE.md still describes the old behavior (stale doc). |
| 13 | Native buttons not in the preview | IN PROGRESS | Preview renders saved buttons, but composerButtons is in-memory only and is not restored from persisted state after a restart; rendering inside WhatsApp Web unverified. |
| 14 | Repeated connection badge on account rows | DONE | Single health card; rows show only their own default badge. |
| 15 | Duplicate installs of the same version | IN PROGRESS | Duplicates were removed and the installed copy matches. But the WiX source has no fixed ProductCode and no AllowSameVersionUpgrades, so a rebuilt same-version MSI can still install side by side. |

## Summary
- 15 audited: 10 DONE, 5 IN PROGRESS, 0 NOT DONE.
- Could not fully verify: live WhatsApp QR/reply behavior and same-version MSI duplication.

---

# QA and verification audit

Read-only audit of the testing and verification state. No build, no app start, no test execution.
Statuses: DONE / IN PROGRESS / NOT DONE only.

## Test inventory

| Test | Covers | Current with code? | Status |
|---|---|---|---|
| tests\LicenseGate.Tests (11 checks) | LicenseGate.IsValid / IsExpired | Yes | DONE |
| tests\ui-smoke\full-ui-regression.mjs (32) | Shell routes EN/AR/RTL, tabs, composer, console errors | No (last edit 12/9; app.js changed 12/10) | IN PROGRESS |
| tests\ui-smoke\tools-open-test.mjs/.ps1 | Each tool card opens in-frame | No | IN PROGRESS |
| tests\ui-smoke\paste-test.mjs (8) | Contacts + contact CSV paste | No | IN PROGRESS |
| tests\ui-smoke\contact-csv-test.mjs (24) | Google contacts file, export, Arabic | No | IN PROGRESS |
| tests\ui-smoke\group-members-test.mjs (12, live) | Groups, extraction, Excel | No | IN PROGRESS |
| tests\ui-smoke\browser-lifecycle.ps1/.mjs (6) | Parked browser, connection | Log 6/6 from 12/9 exists | IN PROGRESS |
| tests\ui-smoke\leads-ui-test.mjs (13) | Leads flows | No | IN PROGRESS |
| tests\ui-smoke\leads-resilience-test.ps1/.mjs | Kill mid-run, resume, persistence | No | IN PROGRESS |
| tests\ui-smoke\web-routes, browser-smoke, captures | Screenshots / open smoke | No assertions | IN PROGRESS |

No solution file, no CI, no test runner and no stored logs in the repo. All UI tests need the running app with a DevTools port on an interactive desktop.

## Features with no automated test
AI Reply engine; Inbox/auto-reply hook; Broadcast/campaigns; WhatsApp write flows; multi-account isolation and Add-account QR; saved numbers and exports; Google Contacts sync; 17 rebuilt tool backends; PhoneRules, ContactTextParser, bracket tokens, Strings reload; daily scheduler and headless Maps commands; MSI install/upgrade/uninstall; DPI scaling; performance claims.

## Claims with evidence vs claims only
Supported: artifact sizes and SHA-256 in the release docs (recomputed and identical); installed exe equals the shipped build; the ZIP WebUI matches the source; the browser lifecycle 6/6 log from 12/9.
Claim only (no stored output or test exists in the repo): the 1.0.3 regression numbers (tools 27/27, UI OK, paste 8/8, inbox OK, AI 7/7), build warnings, performance numbers (2.6 s, 568 ms), live counts, and DONE rows citing composer 11/11, safety 5/5, country-code 2/2, connection-sync 6/6. R53 six rounds has only a summary page.

## Regression risk
The newest stored test log is from 12/9, while 53+ source files changed after the newest test edit, including WebBridge (+337 lines), app.js (+646), all rebuilt tool backends, MainUC and Program, and the new AI/Inbox/Broadcast/Safety/SavedNumbers/GoogleSync/WhatsAppSync modules.

## Proposed minimal test plan (highest risk first)
1. WebBridge contract matrix for all 36 commands with empty/invalid payloads.
2. AI Reply unit tests against a local mock (provider detection, model scoring, generate, persistence).
3. Pure-function tests: PhoneRules, ContactTextParser, bracket tokens, Strings reload.
4. Inbox dispatch with a synthetic store event.
5. Broadcast state machine via the bridge with empty lists.
6. Tool page EN/AR render and one main command per tool; wire LicenseGate.Tests output; DPI screenshots at 125/150 %.
7. Manual, documented: WhatsApp write flows, MSI lifecycle, clean-machine install.

## Summary
- 20 audited areas: 2 DONE, 7 IN PROGRESS, 11 NOT DONE.
- Fastest wins: WebBridge contract matrix, AI Reply mock tests, pure-function tests.
- Some MASTER-CHECKLIST DONE citations have no corresponding test files in the repo.


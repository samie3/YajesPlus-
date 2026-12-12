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









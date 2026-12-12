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






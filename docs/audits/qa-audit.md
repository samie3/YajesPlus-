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

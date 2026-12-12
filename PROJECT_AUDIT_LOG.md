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


# Yajes Plus: where things stand and what is left (read this first)

Updated 24 Dec 2026. Any developer or AI picking this up: start here, then `docs/HANDOFF.md` (real-PC checklists, build, release) and `docs/TRANSFORMATION-PLAN.md` (the original P0 to P3 plan).

## Shipped

| Release | What | Where |
|---|---|---|
| Windows **v1.0.20** (`releases/latest`, the only version the in-app updater offers) | Sending journey and UX of 1.0.20 | tag `v1.0.20` |
| Windows **v1.0.25, v1.0.26** (pre-release since 24 Dec 2026) | P0 multi-account campaigns, scheduling, pause/stop (1.0.23); audit, central `contacts.db`, Saudi-number dedup, one-box Maps search (1.0.24); simpler menu, 26 tools merged into 17 (1.0.25); smart lists, contacts restore, saved Maps searches auto-adding leads, no double sends, DPAPI licence file, atomic writes, escaped previews, Lucide icons, bento Home, plain errors (1.0.26); MSIX Store package. Set back to pre-release after the owner's PC froze on Contacts with 1.0.26 | tags `v1.0.25`, `v1.0.26` |
| Windows **v1.0.27** (pre-release) | Hotfix: Contacts freeze, WhatsApp LID numbers in inbox/saved numbers. See `docs/HANDOFF.md` "HANDOFF 1.0.27" | PR #40, tag `v1.0.27` |
| Mac **mac-v1.0.25** (pre-release) | Parity with Windows 1.0.25 for campaigns, multiple numbers, contacts, scheduling, new menu. Windows-only features show a plain "Windows app only" message | tag `mac-v1.0.25`, see `docs/MAC.md` |

Merged PRs: #32, #33, #35, #36, #37, #38, #39, #40 (all into `release/1.0.0`).

To make a version the public update: after its real-PC check passes, PATCH its release `prerelease: false`, `make_latest: "true"`.

## Rules from the owner (do not break)

- Never change or break the existing Google Maps lead engine. Wrap it, never replace it. No paid APIs (no Places API).
- No fake success: every action gives a real result or a plain, actionable error.
- Simple for non-technical users: few menus, few clicks, plain Arabic and English.
- `YajesForm.cs` and `AssemblyInfo.cs` are CRLF. Files under `mac/` are LF.
- The in-app updater reads `releases/latest/download/update.json`, so a pre-release is never offered. To ship an update to users, publish the release as latest.

## Left to do (code)

1. **Pickers:** search and Select all in the group, account and template pickers (only the contact picker has them).
2. **Mac to 1.0.26:** the Mac router must serve the new `audience.rule-*` (smart lists) and contacts restore commands, the no-double-send dedup and the plain error helper. Today these buttons show an error on Mac.
3. **Mac Windows-only gaps** (each shows a plain message today): Google Maps search, attachments/buttons/templates, groups, auto/AI reply, broadcast, warm-up, Safety Center, background scheduling (Mac schedules run only while the app is open).
4. **P2/P3 leftovers:** page-by-page dropdown audit; wire loading placeholders into the remaining pages; delete unused `ccAccountsCard`/`ccWarmCard`/`ccAllSettingsCard`; remaining warnings in decompiled vendor code.
5. **Pending counts per account** (delivered per account is done; pending is per campaign only).
6. **Brief section 13** (transactions, auth, credential storage): partly done (DPAPI licence, atomic writes); review the rest against `yajes-plus-brief` gap list.

## Left to do (owner only)

1. Run the real-PC check for 1.0.27 first (it fixes the 1.0.26 freeze), then the checklists in `docs/HANDOFF.md` for 1.0.23 to 1.0.26. CI cannot prove real WhatsApp behaviour.
2. Rotate the licence client key on the LicenseBox server (see `docs/AUDIT-1.0.24.md`), then the key can move out of source.
3. Microsoft Store (`docs/MICROSOFT-STORE.md`): open the free Partner Center account, reserve "Yajes Plus" and "ياجس بلس", add 3 repo variables and 5 secrets, do the first submission by hand with a working test activation key. After that `store-submit.yml` uploads each release.
4. Send screenshots of any garbled Arabic.
5. Test the Mac build on a real Mac (two numbers at once, reroute, schedules, SQLite on Apple Silicon and Intel).

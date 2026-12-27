# Yajes Plus: where things stand and what is left (read this first)

Updated 27 Dec 2026. Any developer or AI picking this up: start here, then `docs/HANDOFF.md` (real-PC checklists, build, release) and `docs/TRANSFORMATION-PLAN.md` (the original P0 to P3 plan).

## 1.0.34 (27 Dec 2026, pre-release, not tagged)

- 1.0.33 (UI 2.0) + the Store package cleanup and dead-code pass that was PR #56: Store edition YajesPlus.exe and its own trimmed language tables (`Installer/store/languages`) name no WhatsApp Web / wa-js / WPP, QR sign-in or bulk / unlimited wording; 335 unused Strings fields and unused Web UI functions removed (each re-checked as unused after UI 2.0). No behaviour change in either edition. Notes `docs/release-notes/1.0.34.md` with `.prerelease`.
- New CI check: the csproj version's release notes need a `.prerelease` or a `.release` marker (`tools/release/check-channel.py`), so a version can no longer become the public latest without saying so (1.0.33 had no marker).
- Store package `YajesPlus-Store-1.0.34.msixupload` (build-msi artifact `yajes-plus-store-1.0.34`) is for the next Store update.

## 1.0.33 released (27 Dec 2026)

- Windows **v1.0.33** is the public update (`releases/latest`, the version the in-app updater offers): https://github.com/samie3/YajesPlus-/releases/tag/v1.0.33 (MSI, ZIP, Maps engine zip, SHA256SUMS.txt, update.json, Store `.msixupload`).
- Contents: 1.0.32 + UI 2.0 (PR #57 `hark/ui-v2`, frontend only): one design system, compact shell, one-screen Home and Send, first-run step strip on Home (Activate, Link WhatsApp, Add contacts, First send) instead of the welcome dialog, QR link goes straight to the next step, copy pass AR + EN (long helper lines become (i) tips, also in dialogs), wide-screen column balance. Details `docs/ux-2.0/README.md`, `docs/HANDOFF.md` (1.0.33 entry).
- Checks before release: `ux2-check.py --strict` (ar/en x light/dark x 1366x768/1920x1080), `ux-check.py`, `flows.py`, `lazy-check.py`, `perf.py` with the budget, `store-check.py`, `saved-numbers-check.py`, `onboarding-check.py`; CI green on the PR, `release/1.0.0` and the tag.
- Still open for the owner: the real-PC check of the new interface (first run on a clean PC: strip, QR link, import, first send).

## Shipped

| Release | What | Where |
|---|---|---|
| Windows **v1.0.20** (`releases/latest`, the only version the in-app updater offers) | Sending journey and UX of 1.0.20 | tag `v1.0.20` |
| Windows **v1.0.25, v1.0.26** (pre-release since 24 Dec 2026) | P0 multi-account campaigns, scheduling, pause/stop (1.0.23); audit, central `contacts.db`, Saudi-number dedup, one-box Maps search (1.0.24); simpler menu, 26 tools merged into 17 (1.0.25); smart lists, contacts restore, saved Maps searches auto-adding leads, no double sends, DPAPI licence file, atomic writes, escaped previews, Lucide icons, bento Home, plain errors (1.0.26); MSIX Store package. Set back to pre-release after the owner's PC froze on Contacts with 1.0.26 | tags `v1.0.25`, `v1.0.26` |
| Windows **v1.0.27** (pre-release) | Hotfix: Contacts freeze, WhatsApp LID numbers in inbox/saved numbers. See `docs/HANDOFF.md` "HANDOFF 1.0.27" | PR #40, tag `v1.0.27` |
| Windows **1.0.28** + Mac **1.0.28** (pre-release, tags `v1.0.28`, `mac-v1.0.28`) | Speed: leads/campaign-run scripts load on first use, one redraw per update, unchanged contact lists not resent (`listsSame`), block-drawn long lists, debounced searches (start-up JS 1,034 KB -> 855 KB). Design: search + Select all in every picker, searchable dropdowns, loading/empty states, WCAG AA contrast light + dark, audit fixes. Engine: pending per sending account, inbox hook origin check, DPAPI upgrade of old proxy passwords / AI keys. Mac parity with Windows 1.0.26/1.0.27. CI speed budget. See `docs/AUDIT-1.0.28.md`, `docs/HANDOFF.md` "HANDOFF 1.0.28" | PR #48 `hark/1.0.28` (from #43-#47) |
| Windows **1.0.28** compliance (same tag `v1.0.28`) | Compliance: STOP / إلغاء / إيقاف / توقف / لا ترسل replies put the customer on an opt-out list (time, source, log) that every send path skips together with the block list; opt-out state and stop / allow in Contacts; stop line added to campaign messages (on by default); Arabic + English Saudi occasion templates; backup / restore in one file. See `docs/HANDOFF.md` "HANDOFF 1.0.28" | branch `hark/1.0.28-compliance` |
| Windows **1.0.29** (not tagged, no release yet) | 1.0.28 + Store edition "Website & support" link (Home button, Help page, Settings › About card -> https://plus.yaajes.com/, help@yaajes.com). Version bumped because Partner Center already had a 1.0.28.0 package in the draft submission. Notes `docs/release-notes/1.0.29.md` (+ `.prerelease`). MSI/ZIP same as 1.0.28 | PR #50 (link) + version bump PR |
| Windows **1.0.30** (not tagged, no release yet) | Free 3-day trial on every device (full app: workspace without a key for 3 days, then a key; Store edition: no daily cap for 3 days, then sending locked until a key, 1.0.31/1.0.32). Days left shown in the top bar / Store side panel / activation screen (AR + EN). Notes `docs/release-notes/1.0.30.md` (+ `.prerelease`). Site pricing section https://plus.yaajes.com/#pricing | trial PR + site PR #5 |
| Microsoft Store **edition** (Partner Center submission with the 1.0.30 package) | Second build flavor for the Store: assisted send through WhatsApp's own click-to-chat link and the official WhatsApp Business Cloud API, consent book, opt-out, 3-day full trial then an activation key from the developer (sending locked after the trial); no WhatsApp Web automation, no Maps engine, no ChromeDriver. MSI/ZIP unchanged | PR #41, CI job `store-edition`, artifact `yajes-plus-store-<version>`, `docs/MICROSOFT-STORE.md` |
| Mac **mac-v1.0.25** (pre-release) | Parity with Windows 1.0.25 for campaigns, multiple numbers, contacts, scheduling, new menu. Windows-only features show a plain "Windows app only" message | tag `mac-v1.0.25`, see `docs/MAC.md` |

Merged PRs: #32, #33, #35, #36, #37, #38, #39, #40, #41, #49, #48 (with #43-#47), #50, and the 1.0.29 version bump (all into `release/1.0.0`).

To make a version the public update: after its real-PC check passes, PATCH its release `prerelease: false`, `make_latest: "true"`.

## Rules from the owner (do not break)

- Never change or break the existing Google Maps lead engine. Wrap it, never replace it. No paid APIs (no Places API).
- No fake success: every action gives a real result or a plain, actionable error.
- Simple for non-technical users: few menus, few clicks, plain Arabic and English.
- `YajesForm.cs` and `AssemblyInfo.cs` are CRLF. Files under `mac/` are LF.
- The in-app updater reads `releases/latest/download/update.json`, so a pre-release is never offered. To ship an update to users, publish the release as latest.

## Left to do (code)

Done in 1.0.28 (PR #48): pickers search + Select all; Mac to 1.0.26/1.0.27 (smart lists, restore, no double send, plain errors); dropdown audit, loading placeholders, unused cc* cards removed; pending counts per account; brief section 13 review (inbox origin, DPAPI upgrade of old secrets; transactions and atomic writes were already fine).

1. **Mac Windows-only gaps** (each shows a plain message today): Google Maps search, attachments/buttons/templates, groups, auto/AI reply, broadcast, warm-up, Safety Center, background scheduling (Mac schedules run only while the app is open).
2. **Remaining warnings in decompiled vendor code** (not touched in 1.0.28).
3. **Store edition follow-ups:** split the code so the Store build stops shipping the vendor WhatsApp Web DLLs (WPPHelper and others); export/backup of the consent book; reminders that fire when the app is closed.
4. **Audit leftovers** (`docs/AUDIT-1.0.28.md`): F3 rest (i18n files carry both languages, 263 KB at start), F9 / F14 / F15 addressed in UI 2.0 (`hark/ui-v2`, draft PR; see `docs/ux-2.0/README.md`), F16 (bundle the 25 stylesheets / 37 scripts at build time).
5. After 1.0.28 lands, tighten the time limits in `tools/webui-check/perf-budget.json` once a few CI runs show how noisy the runner is.
6. **After 1.0.28 (compliance), from the review roadmap:** consent capture (consent source and date per contact, "these customers agreed" on import, a consent filter); an optional one-time confirmation reply after an opt-out; reading replies on every linked account (today the inbox reads the auto-reply account and open account windows only).

## Left to do (owner only)

1. Run the real-PC check for 1.0.27 first (it fixes the 1.0.26 freeze), then 1.0.28 (`docs/HANDOFF.md` "HANDOFF 1.0.28": speed/design/pickers, opt-out replies, stop line, backup / restore), then the checklists in `docs/HANDOFF.md` for 1.0.23 to 1.0.26. CI cannot prove real WhatsApp behaviour.
2. Rotate the licence client key on the LicenseBox server (see `docs/AUDIT-1.0.24.md`), then the key can move out of source.
3. Microsoft Store edition (`docs/HANDOFF.md` "HANDOFF Store edition", EN + AR steps in `docs/MICROSOFT-STORE.md`): open the free Partner Center account, reserve "Yajes Plus" and "ياجس بلس", add repo variables `STORE_EDITION_IDENTITY_NAME`, `STORE_EDITION_PUBLISHER`, `STORE_EDITION_PUBLISHER_DISPLAY_NAME` and secret `STORE_EDITION_APP_ID`, re-run the build, then do the first submission by hand with `YajesPlus-Store-<version>.msixupload`, the listing from `docs/store/LISTING.md` and the notes from `docs/store/REVIEWER-NOTES.md` (no activation key needed for review). Optional later: secrets `PARTNER_CENTER_TENANT_ID`, `PARTNER_CENTER_CLIENT_ID`, `PARTNER_CENTER_CLIENT_SECRET`, `PARTNER_CENTER_SELLER_ID` so `store-submit.yml` uploads each non-pre-release tag. Run the Store edition real-PC check first.
4. Send screenshots of any garbled Arabic.
5. Test the Mac build on a real Mac (two numbers at once, reroute, schedules, SQLite on Apple Silicon and Intel).

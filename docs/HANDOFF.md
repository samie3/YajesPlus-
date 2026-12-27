# Yajes Plus: handoff for the next developer

Kept up to date on every push of the working branch. Read `docs/NEXT-STEPS.md` first (what shipped and what is left, 24 Dec 2026), then this, then `README.md`.

> 27 Dec 2026: **UI 2.0** (branch `hark/ui-v2`, draft PR into `release/1.0.0`, frontend only, no C# change): one design system, compact shell, one-screen Home, merged Send tab, Settings and Contacts without duplicates. Audit **F9** (empty Home), **F14** (22 button looks, tokens three times) and **F15** (Cairo TTF -> WOFF2) are addressed there. Every change, before / after and the owner's real screenshots: `docs/ux-2.0/README.md`. Not merged, not tagged.
>
> 27 Dec 2026: version **1.0.32** = 1.0.31 + the owner's final trial rule for the Store edition: **no free use after the 3-day trial**. When the trial ends (no key) every send path is locked through one rule, `StoreSendLocked` (`!StoreUnlocked && StoreLogic.FreeDailyMessages == 0`): a new send (`StoreSessionStart`, which reminders / scheduled sends also start through), Resume, the assisted wa.me step (also for a person already opened) and the Cloud API loop (checked before each message). The app shows "Your free trial has ended / انتهت تجربتك المجانية": to keep using Yajes Plus, get an activation key from us; contact us at https://plus.yaajes.com/ or help@yaajes.com; "Enter activation key" unlocks everything. No shop link, no price, no "buy" wording (removed from store.js, activate.js and the refusal text). Contacts, templates, history and backup stay viewable. Full app (MSI): same behaviour as before (key after 3 days); its trial-ended text now also gives the contact info. Tests: `tools/tests/trial` (day 0 / 2.9 full; day 3 / 3.0001 / 4 / 30 locked on every path, source checks for each path, no buy / daily-allowance wording; key unlocks), `store-check.py` (trial-ended screen with contact info). Docs: `docs/store/REVIEWER-NOTES.md` (full features free for 3 days, then a key from the developer; reviewers get the full 3-day trial), `docs/MICROSOFT-STORE.md`, `docs/NEXT-STEPS.md`. Older entries below that mention a free daily allowance (25 a day) describe 1.0.30 and are superseded. Notes `docs/release-notes/1.0.32.md` (EN + AR) with `.prerelease`. Not tagged, no GitHub release; `releases/latest` stays v1.0.20. Store package `YajesPlus-Store-1.0.32.msixupload` (artifact `yajes-plus-store-1.0.32`).
>
> 27 Dec 2026: version **1.0.30** = 1.0.29 + the **free 3-day trial on every device** (owner's decision: the key price keeps changing, so no fixed price; every device gets an automatic trial of at least 3 days). Section "HANDOFF 1.0.30 (free 3-day trial)" below. Bumped also because Partner Center already holds the 1.0.29.0 package. Notes `docs/release-notes/1.0.30.md` (EN + AR) with a `.prerelease` marker. Not tagged, no GitHub release; `releases/latest` stays v1.0.20. Store package `YajesPlus-Store-1.0.30.msixupload` (artifact `yajes-plus-store-1.0.30`). Site: pricing / trial section at https://plus.yaajes.com/#pricing and /en/#pricing (site PR #5).
>
> 27 Dec 2026: version **1.0.31** = 1.0.30 + a cleaner Store package (certification). Store edition only (`-p:StoreEdition=true`): no `WPPHelper.dll` (the Store build compiles `YajesPlus/Store/WaWebUnavailable.g.cs` instead: same public API, every method throws; regenerate with `python tools/store/gen-wa-web-stub.py` when `lib/WPPHelper.dll` changes); the wa-js bundle moved out of `Properties/Resources.resx` into `Properties/WaJs.resx` (MSI embeds it as `YajesPlus.Properties.WaJs.resources`, Store leaves it out, `Resources.wppconnect` is null there); the Store WebUI copy is an explicit list (store.*, activate.*, styles.css, logo, fonts), so index.html, app.js, pages/, vendor/ and the WhatsApp Web tool texts are not in the package. Owner decisions 27 Dec: **no shop link and no price** in the Store edition, and **no free mode**: 3-day full trial (no cap), then sending is locked (`StoreLogic.FreeDailyMessages = 0`, state `locked`) and Home / New message / Current send show "Your free trial has ended" (buy an activation key or contact us: plus.yaajes.com, help@yaajes.com) with "Enter activation key"; contacts, templates, history, backup stay. Tests: `tools/tests/trial` (day 0, 2.9 unlocked; day 3+ locked; key = unlocked), `store-check.py` (trial-ended screen on every route). Tests: `tools/tests/store-edition` (stub, resource, Store WebUI list and its wording, no purchase/price text in Store texts and docs/store) and `Installer/msix/test-store-msix.ps1` (no WPPHelper.dll / full workspace in the installed package; no file except YajesPlus.exe and legacy `languages/*.json` names wa-js / WPPHelper / web.whatsapp / WhatsApp Web; YajesPlus.exe has no wa-js bundle). Remaining text hits in the Store package: YajesPlus.exe (shared source: identifiers like `isWPPinjected`, `web.whatsapp.com` literals on unreachable MSI paths), `languages/*.json` (legacy WinForms texts), `styles.css` (`.qr` CSS class names). MSI unchanged. Not tagged, no GitHub release; `releases/latest` stays v1.0.20.
>
> 26 Dec 2026: version **1.0.29** = 1.0.28 + the Store edition "Website & support" link (PR #50). Bumped only because Partner Center already holds `YajesPlus.YajesPlus_1.0.28.0_x86` in the draft Store submission and refuses a different package with the same version (the Store needs the fourth part 0, so 1.0.28.1 is not possible). csproj, AssemblyInfo, README at 1.0.29; notes `docs/release-notes/1.0.29.md` (EN + AR) with a `.prerelease` marker; 1.0.28 notes kept. Not tagged, no GitHub release; `releases/latest` stays v1.0.20. Mac stays 1.0.28 (nothing changed there; Mac is versioned on its own). The Store draft gets `YajesPlus-Store-1.0.29.msixupload` (CI artifact `yajes-plus-store-1.0.29`).
>
> 25 Dec 2026: 1.0.28 (PR #48 speed + design + engine + Mac parity, merged with PR #49 compliance) is merged into `release/1.0.0` and tagged `v1.0.28` / `mac-v1.0.28` as **pre-releases**. `releases/latest` stays v1.0.20 on purpose until the owner's real-PC check passes. The real-PC checklists still need the owner.

## Current state (updated 24 Dec 2026)

- **releases/latest = v1.0.20, on purpose.** The in-app updater reads `releases/latest/download/update.json`, so installed copies are offered only 1.0.20 until a later version passes its real-PC check.
- **1.0.22 to 1.0.26 shipped inside v1.0.25 and v1.0.26** (PRs #32, #33, #35, #36, #37, #38 merged into `release/1.0.0`; there are no separate v1.0.22 to v1.0.24 releases). v1.0.25 and v1.0.26 were first published as normal releases; on 24 Dec 2026, after the owner saw "Yajes Plus is not responding" on Contacts with 1.0.26, both were set to **pre-release** and v1.0.20 was made latest again.
- **1.0.27 hotfix** (Contacts freeze + WhatsApp LID numbers): PR #40 `hark/1.0.27-hotfix` -> `release/1.0.0`, tag `v1.0.27`, published as a **pre-release** (`docs/release-notes/1.0.27.prerelease`). Section "HANDOFF 1.0.27" below.
- **1.0.28 quality push** (speed + design audit and fixes, Mac parity): PR #48 `hark/1.0.28` -> `release/1.0.0`, integrating the five stream branches (#43 engine, #44 mac, #45 audit, #46 design, #47 perf). Merged 25 Dec 2026, tag `v1.0.28` + `mac-v1.0.28` (pre-release). Release notes `docs/release-notes/1.0.28.md` with a `.prerelease` marker. Section "HANDOFF 1.0.28" below.
- **1.0.28 compliance** (branch `hark/1.0.28-compliance`, PR into `release/1.0.0`): opt-out keywords (STOP / إلغاء ...) and the opt-out list honoured by every send path, stop line on campaign messages, Saudi occasion templates, backup / restore in one file. Merged (PR #49) and shipped together with PR #48 in tag `v1.0.28` (pre-release); v1.0.20 stays `releases/latest`. Section "HANDOFF 1.0.28" below.
- **Microsoft Store edition** (PR #41 `hark/store-edition` -> `release/1.0.0`): a second build flavor (`-p:StoreEdition=true`, `STORE_EDITION`) packaged only as `YajesPlus-Store-<version>.msixupload`, CI job `store-edition`. The MSI/ZIP build is unchanged. Section "HANDOFF Store edition" below; full details `docs/MICROSOFT-STORE.md`.
- Older entries below (1.0.21 to 1.0.23) describe the state at the time they were written.

- **1.0.21 released as a PRE-RELEASE** (23 Dec 2026): PR #28 `hark/ui-rtl-6` -> `release/1.0.0` merged as merge commit `b99f88f` (parents `40b0c75` = #29 Mac preview, `1d6fbe1` = PR head), tag `v1.0.21` on it, release https://github.com/samie3/YajesPlus-/releases/tag/v1.0.21 (YajesPlus-1.0.21.msi, YajesPlus-1.0.21.zip, YajesPlus-MapsEngine-1.30.1-1248-63ac9915.zip, SHA256SUMS.txt, update.json), `prerelease: true`, not latest: **v1.0.20 is still `releases/latest`**, so installed copies are not offered 1.0.21 (the `docs/release-notes/1.0.21.prerelease` switch worked; nothing had to be patched). CI: PR head `6ebcc93` run 51168385672 green, PR head `1d6fbe1` (polish) run 51177183530 green; `release/1.0.0` push run 51179381262 green; tag run 51179401049 green (build + release). To make 1.0.21 the public update later: PATCH the release `prerelease: false`, `make_latest: "true"` (or ship 1.0.22 without the marker). Section "1.0.21" below; its real-PC checks are open.
- **Mac preview** (#29, `40b0c75`): `mac/`, `build-mac.yml` (own `mac-v*` tags), `docs/MAC.md`. Not part of the Windows release.
- **dev/1.1.0 synced with v1.0.21**: PR #30 `hark/sync-1.0.21-into-1.1.0` (see the 1.1.0 section on `dev/1.1.0`).

- **1.0.20 released** (22 Dec 2026): PR #25 `hark/ux-1.0.20` -> `release/1.0.0` squash-merged as `3dcf304`, tag `v1.0.20` on it, release https://github.com/samie3/YajesPlus-/releases/tag/v1.0.20 (MSI, ZIP, Maps engine zip, SHA256SUMS.txt, update.json; marked latest). CI: PR head `fbc682c` run 51059425775 green; `release/1.0.0` push run 51061700910 green; tag run 51061713394 green (build + release). The real-PC checks at the end of the 1.0.20 section are still open. Before / after journey and click counts: `docs/UX-SEND-JOURNEY.md` (common case 7 clicks -> 4, returning user 9+ -> 4, resend to failed 6+ -> 2). Notes `docs/release-notes/1.0.20.md`.

### 1.0.24: deep audit + P1 data integration (keep current on every push)

State: work in progress, draft PR #35, branch `hark/1.0.24-audit`, stacked on PR #33 (`hark/1.0.23-p0`). Merge #32, then #33, then this. Not merged, not tagged, not released. Version 1.0.24; notes `docs/release-notes/1.0.24.md` (EN + AR); pre-release marker `docs/release-notes/1.0.24.prerelease`. Audit findings: `docs/AUDIT-1.0.24.md`.

- Audit: Web UI audit tool `tools/webui-check/audit.py` (42 routes x AR/EN: page / console errors, unhandled rejections, raw keys, mojibake, HTML injection with a payload in every name); dead-button check (every `data-action` has a handler, every tour target exists) in `tools/tests/bridge-commands`; `System.Text.Json` 10.0.16 with matching `lib\` copies and redirects, CI checks every redirect against the shipped assembly version.
- P1 store: `YajesPlus/Contacts/ContactStore.cs` = `SysFiles\contacts.db` (SQLite): `contacts` keyed by E.164 digits (`PhoneNormalizer.Normalize`) with name, category, address, city, website, email, rating, reviews, place id, Maps link, coordinates, source, first / last import, opt-out; `imports` = history. The contacts grid stays what campaigns send to; it is copied (INSERT OR IGNORE, never moved) into the store on the first preview and kept in step after each import (`YajesForm.LeadsImport.cs`).
- P1 flow (plain words, one screen): one search box on Leads (`lead-query.js` splits "dentists in Riyadh" / "عيادات أسنان في جدة"; separate City under "City (optional)"); Add to contacts (toolbar and the "search finished" card) opens a one-screen summary (new / already saved / skipped / landlines; name differences folded, saved name kept by default, per-number or all choice), one Add button, progress, result, optional campaign list (on, named after the search), "Past additions". Old `maps-to-contacts` / `leads-view.to-contacts` use the same planner.
- Google fix-it: bridge errors carry `code` (`google.not-connected` / `reconnect` / `permission` / `service-off` / `not-configured`); app.js shows a card with the one button that fixes it (Connect / Sign in again / Check for updates) and skips the duplicate toast.
- Tests in CI: `tools/tests/contact-store` (Saudi E.164 forms, field mapping, preview statuses, name choices, re-import adds nothing, stale preview never duplicates, history, opt-out kept, seed from the grid), `tools/tests/lead-query` (search box parsing, wiring).

Not done in 1.0.24 (P1 left): automatic sync of new leads from a saved search's daily refresh into contacts / lists ("Add new leads automatically"), rule-based Audience lists, and the grid becoming a view of the store (B1's full migration). The Maps engine is the existing local scraper; see audit A6 (Google terms, owner decision).

Only a real PC can confirm (1.0.24), on top of the 1.0.23 checklist:
1. Install `YajesPlus-1.0.24.msi` over 1.0.23 with existing contacts and lists: the app starts, every contact and list is still there, a campaign to a list sends to the same people (binding redirects: no FileLoadException anywhere, also Google Contacts sync and AI reply, which use System.Text.Json).
2. Leads: type "dentists in Riyadh" in the one box: the hint says what and where; the search runs and finds places.
3. Add to contacts on that search: the summary counts look right; Add adds them once; they show in Contacts and in the campaign audience picker without a refresh; the list named after the search exists.
4. Run Add to contacts again on the same search: "No new people", nothing added twice. A number already saved as 05... is recognised as the same person.
5. A lead whose number is saved under another name: the saved name stays unless you pick the Maps name.
6. Past additions lists each addition with its time (local time), search and list.
7. Google: with Google disconnected (or access revoked in the Google account), open Google Contacts sync and run it: the card "Connect your Google account" / "Google needs you to sign in again" appears with the button, the button signs in, and the action then works.
8. `%LOCALAPPDATA%\YajesPlus\Data\SysFiles\contacts.db` exists after the first Add, and survives a restart.

### 1.0.23: P0 (multi-account, multi-number campaigns, real controls, scheduling) (keep current on every push)

State: work in progress, draft PR #33, branch `hark/1.0.23-p0`, stacked on PR #32 (`hark/1.0.22`, starts at `dad2410`). Merge #32 first. Not merged, not tagged, not released. Version 1.0.23 (csproj, AssemblyInfo, README). Notes `docs/release-notes/1.0.23.md` (EN + AR). Pre-release marker `docs/release-notes/1.0.23.prerelease`: the release job publishes 1.0.23 as a pre-release (not latest) until the real-PC checklist below passes.

One commit per P0 item (CI on each; shas and run results are in the PR body):
- P0.1 account registry (`94db53e`): `WhatsAppAccounts` keeps every saved account's WebView2 alive in one hidden container; per-account status connecting / connected / logged-out / error, number, profile name; "connected" only after the page probe confirms it; all saved accounts connect at start; `accounts.*` bridge commands + live `accounts` event; modules (auto reply, sync, Broadcast Studio, group campaigns) use an explicit account.
- P0.2+3 multi-number campaigns and controls (`770878f`): `AccountRotation` picks the sender per recipient (signed-out / restricted / at-limit numbers skipped); daily limit per number on every send path, rest stays pending; cooldown and daily count only after a confirmed send; idempotent queue claim (`MarkSending`), `items.account` / `campaigns.paused` columns (guarded ALTER after a one-time backup of `send-queue.db`); `RunControl` makes every wait cancellable and pause-aware; Safety Center pause = hold; paused state persists; bridge answers errors instead of fake success.
- P0.4 scheduling (`15ed90d`): `ScheduleBook` (`SysFiles\schedule-book.json`) claims a schedule before it starts (at most once, also across crash / restart), kept in step with the vendor `db.db` table; due-while-busy starts when free; due-while-closed goes to a catch-up prompt (Send now / Skip); time zone per schedule, repeats keep clock time across DST; Settings > General > Background: tray, start with Windows (HKCU Run, hidden), optional notifications (never required).
- P0.5 quick fixes (`3bd2c19`): Active members Clear / Export command names fixed; contact picker dialog (own scroll list, search, Select all / Select shown / Deselect all, count, sticky Cancel / Done); per-account sent / delivered / failed on the Run page (`SendQueue.ProgressByAccount`); account health (`AccountStatusRules.Health`), 3 failed checks in a row = not connected + recovered.
- P0.6 tests in CI: `tools/tests/campaign-engine` (plan / pick / blocked / daily cap / every recipient at most once / pause, stop, safety hold / cooldown), `tools/tests/scheduler`, `tools/tests/bridge-commands` (every command the Web UI sends has a handler), CI step "Campaign engine, scheduler and bridge command tests".
- P0.7 version 1.0.23, release notes, this section.

What CI proves: the app builds, the pure logic above (rotation, caps, pause / stop, cooldown, schedule claim / catch-up / time zones) passes its tests, every Web UI bridge command has a handler, the installer tests pass. What CI cannot prove: anything against real WhatsApp (no account in CI), the tray / start with Windows on a real desktop session, real notifications, real DPI. Treat every behaviour below as unproven until it is ticked on a real PC.

Only a real PC can confirm (1.0.23), with 1.0.22 installed and at least two linked WhatsApp accounts (two test numbers of your own as recipients):
1. Install `YajesPlus-1.0.23.msi` over 1.0.22: every linked account connects by itself after the upgrade, no QR code asked.
2. Sign one account out on the phone (Linked devices > Log out): the app shows it as signed out (not connected) within a minute; Connect / Show QR code on the Accounts page brings it back after a scan.
3. Warm-up lists every account (accounts 2 and 3 too), each with its own status.
4. Campaign with 2 senders ticked to the test numbers (switch every 1): sends alternate between the two numbers; sign one sender out mid-run: its recipients go to the other number; afterwards nobody got the message twice.
5. Pause and Stop act at once (also during a long pause between messages and while connecting / checking numbers); a paused campaign is still paused after closing and reopening the app, and Resume continues it.
6. Daily cap: set a low daily limit per number; the run stops at the limit and the rest stays pending (resumable next day / after raising the limit).
7. Delivered counts per sending number on the Run page match the double ticks on the phone.
8. Catch-up: schedule a send, close the app before its time, reopen after: the catch-up prompt lists it once; Send now sends it once; Skip never sends it; reopening again does not ask again.
9. Tray: with "keep running in the tray" on, close the window: the app stays in the tray and a schedule still fires at its time.
10. Start with Windows on: after a Windows sign-in the app starts hidden in the tray (no window), and a second start shows the window.
11. Notifications off (in the app and / or blocked in Windows): schedules still run at their time.
12. Time zone + daily repeat: a schedule in another time zone fires at the right local moment; a daily repeat fires again the next day at the same clock time in its zone.
13. Kill the app from Task Manager while a scheduled campaign runs: after restart the schedule is not started again from the beginning (no second start, no duplicates); the unfinished campaign is offered to resume.
14. Active members: Clear (with its red confirm) and Export work on a real group.
15. Contact picker fits on a 1280x720 screen at 125% scaling: list scrolls, Cancel / Done stay visible, Select all / Deselect all and the count work.

### 1.0.22: user data moves to %LOCALAPPDATA% (keep current on every push)

Owner decision (23 Dec 2026): YES, move the user data from `%ProgramData%` to `%LocalAppData%`. Version 1.0.22 (csproj, AssemblyInfo, README). Notes `docs/release-notes/1.0.22.md` (EN + AR). Pre-release marker `docs/release-notes/1.0.22.prerelease` (remove it in a later version to publish normally).

What moved (old -> new):

| Old (up to 1.0.21) | New (1.0.22) | What it is |
|---|---|---|
| `%ProgramData%\YajesPlus\` (whole folder; or `%ProgramData%\<name in datafolder.txt>`, or `WaSender_original` on very old installs) | `%LOCALAPPDATA%\YajesPlus\Data\` | Everything the vendor library and the app keep there: `SysFiles\db.db` (accounts / sessions table, schedules), `Profiles\<account>\EBWebView` (WhatsApp Web sessions of each account), `GeneralSettings_original.txt`, `BlockList.txt`, `FriendlyList.txt`, `KeyMarkers.txt`, `SCParams.txt`, `SysFiles\*.json` (templates, contact lists, saved views, broadcast, inbox, safety, send history, AI reply, Google sync, getting started, WhatsApp contacts / recent), `SysFiles\google.dat`, `SysFiles\maps.db` + `maps-jobs\` (Google Maps leads), `ChromeProfile*_original` (Selenium profiles), `temp\`, `ErrorLogger\` / process logs, `maps-engine.log` |
| `%ProgramData%\WaAutoreplyRules.json` | `%LOCALAPPDATA%\YajesPlus\Data\WaAutoreplyRules.json` | Auto-reply rules (`YajesForm.AutoReply.cs`, `WaAutoReplyForm.cs`) |

Already per user before 1.0.22 and NOT moved: `%LOCALAPPDATA%\YajesPlus\send-queue.db` (sending queue: same file, same content, so a resume after the update can never send twice), `WebView2*\` (the app's own window profiles), `maps-engine\` (Google Maps engine), `logs\`, `startup-status.txt`, `recent-tools.txt`, `yajesplus_crash.log`, `%LOCALAPPDATA%\WASender\datafolder.txt`, the license folder. Exports stay in `Documents\Yajes Plus\Exports`.

How:
- `YajesPlus/AppPaths.cs`: every folder / file outside the install folder in one place (`LocalRoot`, `NewDataRoot`, `DataRoot`, `AutoReplyRulesFile`, `SendQueueFile`, `WebView2Folder(name)`, `LogsFolder`, `MapsEngineRoot`, `StartupStatusFile`, `CrashLogFile`, `RecentToolsFile`, `VendorPointerFile`). All former `Environment.GetFolderPath(...)` call sites for app data now use it (Program, AppFiles/SysFilesBootstrap, SendQueue, StartupStatus, SendDiagnostics, MapsLog, MapsEngineSetup, WebShell, WebUiAssets, ActivateOnline, ToolsHub, GroupFinder / GroupLinks / SocialFinder browsers, auto-reply).
- The closed vendor library (`ProjectCommon.dll`, `WASender.Config`, also used by `ScheduleChecker.exe`) builds every folder as `Path.Combine(%ProgramData%, GetDataFolderName())`, with the name read from `%LOCALAPPDATA%\WASender\datafolder.txt`. `Path.Combine` returns its second part when that part is a full path, so `AppPaths` writes the full path of `Data` into `datafolder.txt` and every vendor path follows without touching the DLL (decompiled with ILSpy to confirm: no other vendor code builds a `%ProgramData%` path). `AppPaths` never uses `SetDataFolderName` (it strips `:` and `\`).
- `YajesPlus/DataMigration.cs` (pure file logic, unit tested): on the first start of 1.0.22, if `Data\yajes-data.txt` (the marker) is missing and an old folder has files: COPY (never move) the old folder into `Data.migrating-<id>` next to `Data`, add `%ProgramData%\WaAutoreplyRules.json`, check every file (size; databases / json / txt / csv / dat / -wal byte for byte with SHA-256), write the marker, then rename to `Data` (atomic). Browser cache folders inside profiles (`Cache`, `Code Cache`, `GPUCache`, `GrShaderCache`, `ShaderCache`, `Dawn*Cache`, `Crashpad`) are skipped (Chromium rebuilds them; cookies, Local Storage, IndexedDB, Session Storage and Service Worker registrations are copied, so WhatsApp stays linked). Junctions are skipped. Paths use the `\\?\` form so profile files deeper than 260 characters copy too. A `Data` folder without marker is moved aside (`Data.before-migration-<time>`), never deleted. Leftover `Data.migrating-*` from a power cut are deleted before a new try (and by uninstall).
- When the copy may not run, the old folder is used for this start (exactly as 1.0.21, including `datafolder.txt` = `YajesPlus` and the old permissions tightening) and the copy is tried on a later start: not the main window process (`--maps-*` background commands, UiShots), another `YajesPlus.exe` running, or an unfinished (`active`) campaign in `send-queue.db` (also when the queue cannot be read). Program.cs sets `dataMigrationAllowed` only after the single-instance lock.
- When the copy fails (locked file, disk full, access denied, check mismatch): the half copy is deleted, the old folder is used, the reason goes to `%LOCALAPPDATA%\YajesPlus\logs\data-migration.log`, and the next start tries again; after 3 failures (`Data.migration-failures` counter) it stops trying automatically (delete that file to retry).
- No old data (new PC / new user): `Data` is created with marker `state=fresh` and nothing is written to `%ProgramData%` any more (the old `TightenDataFolderPermissions` only runs while the old folder is in use; it no longer creates `%ProgramData%\YajesPlus`).
- Per-user isolation: `Data` is under the user's own profile; two Windows users on one PC each get their own copy (the second user's copy only works if that user could read the old shared folder, which 1.0.14+ locked to the last user: then the copy fails and that user keeps the old behaviour, logged).
- Going back to an older version (only by uninstall + install, the MSI blocks downgrades): 1.0.21 and older read `datafolder.txt`, see a full path that is not "YajesPlus", find `%ProgramData%\YajesPlus` still there and point back at it, so they open the backup as it was on the day of the update (changes made in 1.0.22 are not in it).
- Uninstall: unchanged rule, user data is kept (`Data`, the `%ProgramData%` backup, `send-queue.db`); the Google Maps engine is removed as before; new: unfinished `Data.migrating-*` copies are removed (`Installer/make-wxs.ps1` remove-engine script).
- Unsigned download friction (free): MSI summary information (Properties > Details: "Yajes Plus <ver> installer"), Programs and Features: publisher Yajes, icon, `ARPURLINFOABOUT` yaajes.com, `ARPHELPLINK` plus.yaajes.com, `ARPURLUPDATEINFO` the releases page, `ARPCONTACT` help@yaajes.com, `ARPCOMMENTS` (EN + AR); links read from `AppLinks.cs`. `docs/INSTALL-WINDOWS.md` (EN + AR, linked from README and `docs/index.md`): official download places, SmartScreen / browser "keep" steps, SHA-256 check against `SHA256SUMS.txt`, Unblock for the ZIP. The site repo `samie3/yajes-plus-site` was not changed.

Tests:
- `tools/tests/data-migration` (new, CI step "Data folder migration tests"): fresh profile, fresh with only the old rules file, full copy (same bytes, caches skipped, old folder untouched, marker), second start copies nothing, deferred while blocked, failure in the copy (fallback, no half copy, retried), gives up after 3, SHA-256 check catches a changed byte, leftover temp removed, unmarked folder kept aside, sending queue (unfinished campaign blocks the copy, same file and content after it, no second queue, unreadable queue counts as active), the `Path.Combine` redirect, and on Windows a session file deeper than 260 characters.
- `Installer/test-installer.ps1`: before the upgrade it seeds `%ProgramData%\YajesPlus` like a 1.0.21 user (WhatsApp session files in a WebView2 profile, settings-like files, a cache file, `%ProgramData%\WaAutoreplyRules.json`) and an unfinished campaign in `send-queue.db`; checks: the first start after the upgrade waits (old folder used); after the campaign is discarded the next start copies (marker migrated from `%ProgramData%\YajesPlus`, `datafolder.txt` points at `Data`, files byte for byte, every old file present except caches, rules copied, old folder unchanged, queue is the same file with the same campaign, no temp left, db.db present, no crash, app reaches its first screen); ScheduleChecker (vendor code) writes into `Data`; uninstall keeps `Data`, the queue and the `%ProgramData%` backup and removes `Data.migrating-*`; a fresh install with no old data creates `Data` (state fresh) and writes nothing to `%ProgramData%`; Programs and Features shows the help / update / support links. `build-msi.yml` now picks the full-upgrade source as the newest published release older than the build (pre-releases included, versions compared as numbers, suffix tags ignored), so 1.0.22 upgrades from 1.0.21; the next two older releases plus `releases/latest` get a quick silent upgrade + uninstall check (`-ExtraPreviousMsiUrls`).

Only a real PC can confirm (1.0.22 data move), with a real 1.0.21 (or 1.0.20) install that has a linked WhatsApp account:
1. Before updating: note the accounts, a few contacts, a template, an auto-reply rule, the block list, a Google Maps search and the language. Close Yajes Plus.
2. Install `YajesPlus-1.0.22.msi` over it. First start: no QR code is asked for the linked account(s); WhatsApp opens signed in; contacts, templates, saved lists, saved views, campaign results, Maps leads, auto-reply rules, block list, language and other settings are all there.
3. `%LOCALAPPDATA%\YajesPlus\Data\yajes-data.txt` says `state=migrated`; `C:\ProgramData\YajesPlus` still exists with the old files and dates; `%LOCALAPPDATA%\YajesPlus\logs\data-migration.log` has one "Copied N files" line. Note how long the first start took (time of the copy is in the log).
4. Change something (add a contact), restart: the change is there (the app uses `Data`, not the old folder).
5. Unfinished campaign: on a 1.0.21 PC, start a campaign to the two test numbers and close Yajes Plus from Task Manager mid-way; install 1.0.22; first start shows "Campaign not finished" and the log says the copy waits; Resume: only the not-yet-sent number gets it, nobody twice; next start copies.
6. A second Windows user on the same PC: their own empty (or copied) data; the first user's accounts are not visible.
7. Auto reply runs with the copied rules; a scheduled campaign set before the update runs at its time.
8. Uninstall: `Data` and `C:\ProgramData\YajesPlus` are still there; reinstall 1.0.22: everything is back without a new copy.
9. SmartScreen / browser warnings appear as described in `docs/INSTALL-WINDOWS.md`; Settings > Apps shows publisher Yajes, icon, the support and update links.

### 1.0.21: Arabic-first six-screen UI (keep current on every push)

State: merged (PR #28, `b99f88f`), tagged `v1.0.21`, published as a pre-release. Branch `hark/ui-rtl-6` (from `release/1.0.0` at `f0b569d`, = v1.0.20). Version 1.0.21 (csproj, AssemblyInfo, README). Notes `docs/release-notes/1.0.21.md` (EN + AR). Published as a **pre-release** (not latest): `docs/release-notes/1.0.21.prerelease` makes the release job set `prerelease: true`, `make_latest: false` (`build-msi.yml` step "Pre-release or latest"), so installed copies (ReleaseFeed reads `releases/latest/download/update.json`) are not offered it. Remove the marker file in the next version to publish normally. CI and release ids: "Current state" above.

Design target: Google Stitch export "compact RTL icon interface" (six screens: compact_overview, quick_send_import, audience_leads, automation_reply, 26_compact_tools_grid, accounts_settings). Offline: no CDN, icons are the inline SVG `ICONS` map, Cairo is bundled.

What changed (Web UI only, plus three small C# changes):
- `index.html`: `<html lang="ar" dir="rtl">`; side bar with exactly six `.nav-item`s (`data-route` = the screen's first route, `data-screen` = screen id; favorites group removed from the side bar, favorites stay in Tools); top bar = screen icon + title (`#page-crumb`) + sub-tabs (`#screen-tabs`), search, language, window buttons. New `ux21.css` (loaded last) and `i18n-ux21.js` (loaded after the other i18n files; its keys win, EN + AR, same key sets).
- `app.js`: `SCREENS` (screen -> routes and sub-tabs), `ROUTE_ALIASES`, `resolveRoute`, `screenOf`, `paintScreenChrome` (title, icon, sub-tabs; Audience uses `audienceTabs`, Settings uses `settingsTabList()` + an Accounts tab), `x21AfterRender` (Automation side column, Audience Maps bar, LTR pass). `ltr(value)` / `ltrNumbers(root)` (also `YAJES.ui.ltr`, `YAJES.ui.ltrNumbers`): in Arabic, text runs with digits plus `+ / : % K - , .` (phones, 2/80, 63.1K, v1.0.21, times) are wrapped in `<span dir="ltr" class="ltr">`; runs on every content change from the existing primaries observer and on the top bar. `composerParts()` splits the composer into editor card + preview so `campaigns()` is a studio (editor beside launch panel + preview); `composer` now opens `campaigns`. `isComposeRoute()` replaces the old `route === "composer"` checks. Tools grid `toolTile()` (5 columns, short names `x21.tool.<id>`, description as tooltip, star, same `data-tool-id` / `tool-card-open` / Enter-opens-first-match). `checkForUpdates(auto, thenInstall)` + Control center "Update now" (`x21-update-now`: check, then the existing install dialog). Body carries `data-screen` and `data-page-route` (never `data-route`: the click handler treats any ancestor `[data-route]` as a link).
- `pages/quick-send.js`: two columns (numbers + message | live WhatsApp preview + send dock). New: preview bubble (`messageVariables.fill` for the first number), Now / Later in the dock (Later opens More options at the date), Clean (`qs-clean`: up to 60 numbers rewritten from `numbers.parse`, longer lists lose repeated / empty lines), Paste (`qs-paste`) and Ctrl+V anywhere outside a field (`numbers.clipboard`; not added twice when the box already holds it), drop text / .txt .csv .vcf .json .tsv on the page (Excel opens Import file). Run card, Pause / Resume / Stop, retry not-sent, Test to me, skip-sent, safe mode, accounts, pace, `campaign.start` payload unchanged.
- `pages/auto-reply.js`: inline add row (`#ar-inline`) uses the same `saveEditor` (same checks, same `auto-reply.save` payload) as the dialog. `pages/leads.js`: `YAJES.leads.quickStart(what, where)` runs the existing quick search (used by the Audience Maps bar). `contacts-plus.js` / `.css`: contacts grid rows 36px (virtual list row height and CSS together). `tour.js`: selectors for the new top bar and grid.
- C#: `YajesForm.AutoReply.cs` new read-only `auto-reply.test` (runs text through `AutoReplyMatchRule(AutoReplyRulesSnapshot(), text)`, returns matched / keyword / type / fallback / reply / attachments; nothing sent or saved) for the Automation test box (falls back to `ai-reply.generate` only when `inbox.state` says AI replies are on). `Strings.selectedLanguage` default Arabic and `ActivateOnline.ReadLanguage` default "ar" (only when no language was saved). No other C#, no new bridge payload changes.
- Old routes: `home`, `quick-send`, `campaigns`, `campaign-run`, `campaign-results`, `contacts`, `leads`, `contact-csv`, `group-members`, `auto-reply`, `ai-reply`, `tools`, every tool route, `settings`, `accounts` keep their ids (RunTick's `runHomeRoute` "quick-send", schedules / resume "campaign-run", tour, notices, `OpenWebPage` all unchanged). Redirects: `composer`, `compose` -> `campaigns`; `groups` -> `contacts` (Groups tab); `recent-chats` -> `contacts` (Recent tab); `activity` -> `settings` (Advanced, as before); new short ids `overview`, `send`, `audience`, `automation`, `control`.
- Polish (second push on the PR, 23 Dec 2026), UI only: Automation toggles are one compact row (`engineToggleHtml` takes a short label key `autoReply.short.*` + icon; full name + hint are the tooltip and the switch's aria-label; same `data-engine-toggle` inputs and `inbox.save`), the inline add-rule row stays on one line (short placeholder `autoReply.senderShort`, button `autoReply.addShort`), and the Automation side column has a "Smart reply" card (`app.js` `aiCardHtml` / `loadAiCard`: read-only `ai-reply.state`: key saved or not + provider, reply style = `systemPrompt`; "Key & style" (`x21-ai-open`) opens `#ai-reply` and focuses `#ai-key`). Audience > Map leads (`pages/leads.js` `render`, `leadRow`, `resultsTable`): one-line summary, results search + filters + Map / To contacts / Export on one line, then the selection bar ("Send to selected" = the existing `sel-campaign` dialog), the table with 36px rows (vlist `rowHeight` 36, `contacts-plus.css` `.lx-vt` 36px), a header box that ticks every drawn row (`data-leads-select-all`) and a Status column with dots (Ready / Landline / Contacted / No phone; replaces the kind badge and "contacted" chip in the phone cell); searches and the foldable map sit side by side under the table (`map-jump` shows and scrolls to it). Side bar: labels never wrap (nowrap + 5px gap) and the contacts badge is compact from 1,000 (2K, full number as title). New keys in `i18n-ux21.js` (`x21.ai.*`) and in the page dictionaries (`autoReply.short.*`, `leads.colStatus`, `leads.st.*`, `leads.selectShown`, `leads.sendSelected`, `leads.mapJump`), EN + AR.
- Local check (not in CI): `tools/webui-check/` (`mock-bridge.js`, `check.py` = every route AR + EN at 1280x1024: page errors, raw keys, horizontal overflow, landing route; `interact.py` = rail 192/56 remembered, Ctrl+V, Clean, preview, Later, studio, test box, inline rule, toggles on one row, AI key & style card, leads 36px rows / status dots / select all / send to selected / map button, side bar labels on one line, top-bar settings tabs, language switch; `shots.py` = the six screens + Map leads). Needs `pip install playwright` + `playwright install chromium`.

Only a real PC can confirm (1.0.21 UI):
1. Fresh install opens in Arabic, right to left; an install that had English saved stays English; the language button switches in place both ways.
2. Side bar: six items, fold to icons and back, still folded after a restart; nothing cut at 1280x1024 and at 100 % / 125 % Windows scaling.
3. Send: Ctrl+V outside the box with numbers copied from Excel fills the box once; dropping a CSV fills it; dropping an .xlsx opens Import file; Clean leaves one line per number; the preview shows the first name; Send to N, Test to me, Pause / Resume / Stop and "Send again to the ones not sent" behave as in 1.0.20.
4. Scheduled campaign: write the message, pick Later, Schedule: the schedule appears in Scheduled sends and runs at the time.
5. Audience: the Maps bar starts a real Google Maps search on the Leads tab; contacts list (50k) scrolls smoothly with the 36px rows; selection, Send to selected and saved views still work.
6. Automation: a rule added from the inline row is in `WaAutoreplyRules.json` and replies on WhatsApp; the test box shows the same rule the bot would use; with AI replies on and no rule, it shows an AI answer.
7. Tools: every tile opens its tool in Arabic and English; star / recent work.
8. Accounts & settings: every switch from 1.0.20 is still there and saved; "Update now" finds and installs a newer release (test with a later version).
9. Arabic text with phone numbers, 2/80, times and versions reads correctly everywhere (no reversed numbers).

### 1.0.20 (keep current on every push)

- Send page (`WebUI/pages/quick-send.js`, rewritten; `send20.css`, `i18n-send20.js` EN + AR, both in `index.html`): one column, three cards. (1) Numbers box: fills itself from the clipboard when it holds 2+ numbers (`numbers.clipboard` + `numbers.parse`, same as the paste dialog), live count / repeats / invalid, country code hint from `state.advanced`; Import file = new bridge `numbers.file` (`YajesForm.Numbers.cs`: `PickImportFile` + `ImportContactsFromFile`, returns "+number name" lines). With the box empty the audience picker (`audience-picker.js`, unchanged) is the audience and is shown open. (2) Message card unchanged. (3) Send: Send to N (Ctrl+Enter in either box), Test to me, WhatsApp line, folded More options with the defaults on its summary (account(s), pace, when, name, skip-sent via `save-skip-sent`, safe mode, rotate versions).
- Audience from the box: `recipients.text` in `campaign.start` / `review.campaign` / `testsend.send` (`YajesForm.Audience.cs` `ApplyContactAudience` -> `AudienceFromText`, `ContactTextParser` with `PhoneRules`). Not written to the contacts, lists or the remembered choice. A known contact keeps its columns for variables.
- Progress in place: `campaign.start` payload `stay: "quick-send"` -> `StartRunInApp(run, homeRoute)` sets `runHomeRoute`; `RunTick` opens that route instead of `campaign-run` (first open and after the QR view). `app.js` re-sends every `campaign-run` message as the `yajes:campaign-run` window event; the Send page draws a run card (bar, sent / failed / skipped / left / delivered, current, ETA, Pause / Resume / Stop / Skip check / Show WhatsApp). Schedules, Resume and Campaigns still use the run page.
- Retry: new `campaign-run.not-sent` (`YajesForm.CampaignRun.cs` `RunNotSentTargets`, via `BuildRunRow`): failed + never reached, minus sent, skipped (block list, safe mode, interrupted) and not on WhatsApp (`ContactNotFound`, `NotAvailable`). The page closes the finished run, puts those numbers in the box and opens the review. The box is emptied when a send starts.
- Welcome dialog (`app.js` `maybeShowOnboarding`): primary button "Send a message" opens the Send page; the five steps stay listed.
- `pages/campaign-run.js`: no finished toast while the Send page is open. New `send` icon in `app.js` `ICONS`.
- Sending engine, queue, safety guard and review unchanged.

Only a real PC can confirm (1.0.20):
1. Copy numbers from Excel, open Send: the box is filled, the count and the +966 handling are right; Import file with a real Excel / CSV puts the numbers (and names for [NAME]) in the box.
2. Send to the two test numbers with WhatsApp not linked: QR view, scan, the app returns to the Send page and the run card shows progress; Pause / Resume / Stop work.
3. A number without WhatsApp and one that fails: the finished card offers "Send again to the ones not sent" with only the failed one; the review opens; nobody gets the message twice.
4. The pasted numbers are not added to Contacts; with the box empty, a saved list from the picker is used.
5. Arabic: the page, the run card and the review read right-to-left with numbers left-to-right.

### Before 1.0.20

- **1.0.19 released** (21 Dec 2026): PR #24 `ux-1.0.19` -> `release/1.0.0` merged as merge commit `24dd906` (parents `eeb27e6`, `2193d29`), tag `v1.0.19` on it, release https://github.com/samie3/YajesPlus-/releases/tag/v1.0.19 (MSI, ZIP, Maps engine zip, SHA256SUMS.txt, update.json; marked latest). CI: PR head `2193d29` run 50890135249 green; `release/1.0.0` push run 50890290170 green; tag run 50890292386 green (build + release). Contents: round 3 + A + B + C, the eight UX 2.0 PRs (#16 to #23), `release/1.0.0` README merged back, skip-sent default restored to ON, Yaajes Data import names. Section "1.0.19" right below; the real-PC checks at its end are still open.

### 1.0.19 (keep current on every push)

How the branch was built:

| Step | Commit | What |
|---|---|---|
| Round 3 | `7692a93` | Octopus merge of v1.0.18 `80762ff` + `ux3/audience` `85a635c` + `ux3/compose` `32594b1` + `ux3/wa` `2b54293`; version 1.0.19 (csproj, AssemblyInfo, README). |
| A (`ux-1.0.19`) | `c39064a` | Features on top of round 3. |
| B + C | merge commit on `ux-1.0.19` | Octopus merge with parents `c39064a`, `ux19/engine` `1d49df7` (B, from `ux3/wa`), `ux19/contacts` `79bd891` (C, from `ux3/audience`); plus the 1.0.19 notes, this section and the five-step welcome. |
| UX 2.0 | eight merge commits on `ux-1.0.19` | PRs #18 `ux20/shell` (first), #16 `ux20/overview`, #21 `ux20/audience`, #19 `ux20/campaign-monitor`, #20 `ux20/control-center`, #22 `ux20/maps`, #23 `ux20/ai-reply`, #17 `ux20/tools`, each a merge commit with the PR head as second parent (GitHub marks the PRs merged). |
| README | `42f9ee2` | Merge of `release/1.0.0` (`eeb27e6`, plain-language README) into `ux-1.0.19`: the new README kept, with the 1.0.19 version, build commands and the wa-js / libphonenumber license notes. |
| Skip-sent default | `c6e3efa` | Owner decision (21 Dec 2026): "Skip numbers already sent" ON by default (round 3 `2b54293` had flipped it off). `YajesForm.Safety.cs` default `cooldownEnabled = true`, a saved choice is kept (off stays off), `save-skip-sent` defaults to on, switches show on in Settings > Sending, Control center, campaign More options, Safety Center. `RunOnce` (never twice in one run) unchanged. |
| Yaajes Data import | `da4458a` | `ContactFileImporter`: `BusinessNameWords` ("Business Name", "اسم النشاط", company / shop / store name ...) fill the name ([NAME]) when the file has no person name or First name column; a column of links (wa.me, api.whatsapp.com, http) is not used as a phone column unless it is the only one with numbers. Tests in `tools/tests/contact-import`. |

What each part does:
- **Round 3** (owner's test of the 1.0.13 test MSI): Compose has one message with "Add variation" instead of five tabs, template row at the top, real attachment previews in Compose and Quick send (`compose3.css`, `i18n-compose3.js`). Saved contact lists with one-click select, pick contacts, remembered choice for Quick send and Campaigns (`audience-picker.js`, `YajesForm.Audience.cs`). Native start screen over the WebView until the page loads (no blank white window); storage copy capped at 3 s / 2 attempts. Round 3 also turned "Skip numbers already sent" off by default; that was undone in 1.0.19 (owner decision: ON by default, see the table above). Groups synced from the connected WhatsApp in the background (after connecting and every 6 h, new groups added, nothing removed). Buttons sent as text that always arrives (`ButtonFallback.cs`) with a one-line note in the Buttons dialog.
- **A** (`YajesForm.Launch19.cs`, `ux19.js`, `ux19.css`, `i18n-ux19.js`): Send a test to me (composer, Campaigns, Send page; bridge `testsend.*`); review before Start (recipients, skipped by reason, time, account, preview; `review.*`, `YajesForm.Campaign.cs` `DropUnusableTargets`); "/" saved replies in message boxes; getting-started checklist on Home (`getstarted.*`, five steps); Group Finder / Social Finder browsers suspended between searches (`UI/ToolBrowserIdle.cs`).
- **B** (`ux19/engine`): phone line kinds from libphonenumber ranges for SA, AE, KW, QA, BH, OM, EG, JO (`Contacts/PhoneMetadata.cs`, generated by `tools/phonemeta/gen-phone-metadata.py`; `PhoneNormalizer`), Maps landlines / toll-free flagged (badge in Leads, note in the chat box, count when adding to contacts). 24 of 27 `pages/*.js` load the first time their page opens (`app.js` `LAZY_PAGES`, `loadPage`, cache stamp `?v=`); only `paste-numbers.js`, `leads.js`, `campaign-run.js` stay in `index.html`. Delivered / read ticks per message in `send-queue.db` (`SendQueue.cs`, bridge v3 acks in `assets/wa/wa-bridge.js`), shown on the run page and in reports. Optional typing before each message (`SendTyping.cs`, Settings > Sending, `advanced.typingIndicator`, off by default).
- **C** (`ux19/contacts`): import wizard replacing the direct import (`YajesForm.ContactImport.cs`, `ContactFileImporter` mapping + opted-out + `All`): guesses phone / name / city / tags columns, dropdowns to fix them, valid / invalid / duplicate / existing / opted-out counts, import and save as list. Saved views for Contacts and Leads (`YajesForm.SavedViews.cs`, `views.*`, `leads-view.*`). Lists draw only the rows on screen (`YAJES.vlist` in `contacts-plus.js`, loaded by `app.js` after the first screen; 52k contacts / 60k leads). Leads filters (category, city, contacted, sort), filtered export and add-to-contacts.

- **UX 2.0** (eight PRs, all from `50593b2`; screens from the Stitch mockups, same bridge commands and saved keys unless listed):
  - #18 `ux20/shell`: design tokens `--ux20-*` and shared components in `ux20.css`, restyled sidebar / top bar / footer, Stitch dark palette, live dot on Campaigns while `state.running` (`app.js` `renderChrome`), `YAJES.ux20` HTML helpers (chip, dot, stat, progress, empty, tone) in `shell.js`.
  - #16 `ux20/overview` (`ux20-overview.css`, `i18n-ux20-overview.js`): Home next best action (unfinished campaign, running campaign, next checklist step, ready), account health card (WhatsApp, accounts via `list-accounts`, send queue, Safety Center via `safety.state`, each polled at most every 15 s while Home is open), audience card, shortcuts. The 1.0.19 five-step checklist is kept inside the next-action card.
  - #21 `ux20/audience` (`audience.css`, `i18n-ux20-audience.js`, `contacts-plus.js`, `audience-picker.js`): `ui.audienceHeader` / `ui.audienceTabs` in `app.js` (Contacts, Recent chats, Groups, Map leads; the leads count comes from the `yajes:leads-stats` event of `pages/leads.js`), groups Can send filter, row selection in the contacts grid with Save as list (`audience.list-create`) and Send to selected (`YAJES.audiencePicker.usePhones`).
  - #19 `ux20/campaign-monitor` (`pages/campaign-run.js`, `runner.css`, `i18n-runner.js`): metric cards, safety guard, ticks per recipient from the new `campaign-run.ticks` (`YajesForm.CampaignRun.cs` `RunTargetTicks` -> `SendQueue.AcksByTarget`), the review kept with the run.
  - #20 `ux20/control-center` (`ux20-control.css`, `i18n-ux20-control.js`, `pages/safety.js`): Settings opens on the `overview` tab (Control center); General / Sending / Connections / Maps / Advanced / About unchanged. Accounts health chips; Safety Center status hero and today's cap meter. `tour.js` and `tools/uishots/UiShots.cs` know the new tab.
  - #22 `ux20/maps` (`pages/leads.js`, `maps.css`, `i18n-maps.js`): quick search (what + where, presets, saved with `maps-save-job` then run), steps card on an empty page, finished-search banner, row selection with Save as list (`audience.list-from-text`) and Campaign with selected (`YAJES.audiencePicker.select` + `audience.last-save`), header Start a campaign.
  - #23 `ux20/ai-reply` (`pages/ai-reply.js`, `pages/auto-reply.js`, `ux20-ai.css` loaded by those pages, `YajesForm.InboxRecent.cs`): AI Reply desk (status chip, Start/Pause, recent replies, follow-up via the new `inbox.send-manual`, rules-only / rules-then-AI, rule keywords). Recent replies and today's count come from the reply engine and are kept in memory only (`inbox.state` `recent`, `repliesToday`).
  - #17 `ux20/tools` (`ux20-tools.css`, `i18n-ux20-tools.js`): Tools hub grouped by job (`TOOL_JOBS` in `app.js`; a tool missing there falls back to its category), bilingual search ranked by the palette finder (/ focuses, Enter opens the best match, Esc clears), filter chips with counts, favorites and recent, the page script preloaded on hover/focus through `loadPage` (pages stay lazy).
  - No PR adds a `pages/*.js`; `LAZY_PAGES` unchanged (24 lazy, 3 script tags).

Merge of B and C (conflicts and how they were resolved):
- `YajesPlus/WebUI/index.html`: A's tags kept (`audience.css`, `compose3.css`, `ux19.css`, `i18n-compose3.js`, `i18n-ux19.js`, `audience-picker.js`, `ux19.js`) and B's lazy loading kept (the 24 `pages/*.js` tags dropped, comment points to `LAZY_PAGES`). A added no new `pages/*.js`; A's changes to `pages/quick-send.js` only use `YAJES.audiencePicker` / `YAJES.ux19`, which load at start, so Quick send works lazily. `contacts-plus.js` / `.css` are not in `index.html`; `app.js` adds them.
- `YajesPlus/WebUI/app.js`: merged without conflict (A, B and C edit different parts).
- `YajesPlus/WebUI/pages/leads.js`: C's virtual list replaces the old table body; B's `kindBadge(row.phoneKind)` moved into C's `leadRow` (the drawer, chat box note and landline toast from B kept).
- Not a text conflict, fixed by hand: C's `leads-view.rows` did not return `phoneKind` and `leads-view.to-contacts` did not count landlines, so B's badges and warning would have disappeared from the new list. `YajesForm.SavedViews.cs` now returns `phoneKind = MapsPhoneKind(...)` and `landlines`.
- Not a text conflict, fixed by hand: B's `PhoneNormalizer` needs `PhoneMetadata.cs`; C's new `tools/tests/contact-import` (and the older `tools/tests/import-files`, not in CI) did not link it and failed to build. Both csproj files now link it. `import-files` expected the pre-wizard counting of a number repeated in the file (existing 3, duplicate 0); C changed it to existing once + duplicate once (existing 2, duplicate 1), so the expectation was updated with a comment.
- `.github/workflows/build-msi.yml`: merged without conflict; C's "Contacts import wizard tests" step sits next to the existing test steps (B added no new step; B's tests extend the existing send-queue, phone-parser, wa-bridge and wa-readiness projects).

Also in the merge commit: release notes `docs/release-notes/1.0.19.md` (EN + AR); first-run welcome shows the five checklist steps (connect, import, template, test, first campaign; `onboarding.*` in `i18n.js`, `onboarding.campaign.body` also in `i18n-sending2.js`); "Show typing before each message" is in the Ctrl+K settings search (`shell.js` `SETTINGS`).

Merge of the UX 2.0 PRs (in the order above; each PR passed CI on its own):
- `YajesPlus/WebUI/index.html` (#16, #21, #20 against the earlier ones): only stylesheet links and i18n script tags; all kept (`ux20.css` before the page sheets).
- `YajesPlus/WebUI/audience-picker.js` (#22 against #21): both new methods kept (`usePhones` from #21, `select` from #22).
- `YajesPlus/WebUI/pages/leads.js` (#22 against #21): #22's `headerActions()` (New search + Start a campaign, refreshed in `#leads-head-actions`) placed inside #21's Audience header and source tabs; #21's `leadsHeaderActions()` dropped. Leads rows keep #22's select column, the 1.0.19 phone kind badge and the contacted chip.
- Everything else merged without conflict. Checked after the merge with a mocked bridge in headless Chromium: every route in EN and AR, no JS errors, no missing Arabic keys, no raw keys on screen; contacts virtual list (20,000 rows) and leads list with landline badges, selection bars, Tools search, Ctrl+K typing setting.

Only a real PC can confirm (no WhatsApp account in CI):
1. First start on a clean PC: start screen, then the five-step welcome; no blank white window.
2. Send a test to me arrives on the owner's own WhatsApp with names and files filled in; review before Start shows the right counts and Start sends.
3. Delivered / read ticks change on the run page and in reports when the recipient's phone gets / reads the message.
4. Typing on: the recipient sees "typing…" before each message; off (default): no delay added.
5. Buttons-as-text message arrives on an iPhone and on Android.
6. Groups appear by themselves after connecting (background sync) and nothing is removed.
7. "Skip numbers already sent" is on after a fresh install and after the update from 1.0.18 (unless it was switched off before): numbers messaged in the last 14 days are skipped and counted in the review; switched off, nobody is skipped; a number twice in one list is sent once either way.
8. Leads from a real Google Maps search: landline / toll-free badges are right for Saudi numbers; Add to contacts shows the landline count.
9. Import wizard with the owner's real Excel / CSV / vCard files: column guesses, counts, opted-out numbers skipped, save as list.
10. Saved views (Contacts, Leads) still there after a restart; 50k-row lists scroll smoothly on the owner's PC.
11. Every tool page opens the first time from Tools (lazy loading), in Arabic and English.
12. Group Finder / Social Finder: a second search after a pause still works (browser resumed); memory drops between searches.
13. Attachment previews (image, video, PDF) in Compose and on the Send page; saved contact lists in Quick send and Campaigns remember the last choice.
14. UX 2.0: Home account health matches the real accounts and Safety Center; the live campaign page shows ticks per recipient; the AI Reply desk lists real replies and a typed follow-up arrives; Google Maps quick search runs and Campaign with selected opens Campaigns with those leads.
15. Import a real Yaajes Data export (Excel / CSV): the name column is "Business Name" / "اسم النشاط", [NAME] fills with the shop name in Send a test to me, and the WhatsApp link column is listed as an extra column, not as a phone.

- **1.0.18 (paste numbers, resend setting, fewer Google permissions, auto-close)** on branch `fix-1.0.18` (from `release/1.0.0` at `4b0c26f`, = v1.0.17), PR into `release/1.0.0`. Not merged, not tagged. All rows done; CI green. Checklist right below, updated on every push.

### 1.0.18 checklist (keep current on every push)

| # | Item | State |
|---|---|---|
| 0 | Branch `fix-1.0.18`, version 1.0.18 (csproj, AssemblyInfo, README), this checklist | done |
| 1a | Google: fewer scopes at connect, extra scopes only when the feature is used (incremental auth) | done: `GoogleConfig.BaseScopes` = openid, email, drive.file (all non-sensitive; "profile" dropped). Contacts (`contacts` for save, `contacts.readonly` for import) and Calendar (`calendar.events`) asked on first use: `YajesForm.Google.cs` `GoogleEnsureScopeAsync` (from `GoogleRun(work, scope)` and the campaign calendar sync), `GoogleClient.SignInAsync(..., extraScopes)` with include_granted_scopes. Card shows "asked the first time you use it" |
| 1b | Google: in-app note (AR/EN) that the "unverified app" warning is expected until Google verifies the app | done: `google.unverifiedNote` (AR/EN) on the Google card and in the busy dialog while Google asks for Contacts/Calendar (with Cancel) |
| 1c | `docs/google-verification.md` (owner steps) + privacy policy text; PR on `samie3/yajes-plus-site` for /privacy if missing | done: `docs/google-verification.md` (owner steps AR/EN, scope justifications, demo video script), `docs/privacy.md` updated, logo `docs/brand/google-oauth-logo-120.png`; site PR https://github.com/samie3/yajes-plus-site/pull/1 adds /privacy/ and /en/privacy/ (not merged) |
| 2 | Overview > Import contacts: paste icon (clipboard numbers, any separators, Arabic digits, +966/00966/05, duplicates removed, count) | done: paste icon (clipboard) next to Import contacts in the Overview next-step card and in the Overview shortcut tile (`pasteIconButton`, tooltip `home.pasteNumbers` AR/EN). Opens the existing paste dialog (`pages/paste-numbers.js`): filled from the clipboard, any separators, Arabic digits, +966/00966/05 normalised by `ContactTextParser`, repeats removed, count shown before and after adding |
| 3 | Setting "Skip numbers already sent" (ON by default) in Settings; never twice within one run | done: Settings > Sending and the campaign More options: switch "Skip numbers already sent" (on by default) = the Safety Center cooldown (`cooldownEnabled`, 14 days; one setting, so the Safety page stays in step), bridge `save-skip-sent`, `advanced.skipSent/skipSentDays`. New `YajesPlus/RunOnce.cs`: one message per number (or group) per run in `RunSingle`/`RunGroup`, also after a resume; tests in `tools/tests/phone-parser` (now run in CI) |
| 4 | Google return page: minimal, auto-close attempt, app to front | done: `GoogleClient.ResultPage` = one line AR/EN ("Done — return to Yajes Plus"), tries `window.close()` at 0/0.3/1.2 s; `GoogleClient.BrowserReturned` brings the app to the front the moment the browser comes back (before the token exchange), also on failure. Why no popup flow: see "1.0.18: Google return tab" |
| 5 | Cheap leftovers: Compose last tab cut at narrow width; Overview step chips truncate Arabic | done (CSS only, `ux16.css` "1.0.18"): Compose message tabs wrap instead of scrolling the 5th tab out of sight (seen at 1010 px); Overview step titles wrap instead of "…" |
| 6 | Release notes `docs/release-notes/1.0.18.md` (EN+AR), PR, CI green | done: notes `docs/release-notes/1.0.18.md` (EN+AR); PR #15; CI green on `bee7a31` (run 50748934817; also e71b162, 5d62350, 5046c48). Waiting for the owner real-PC test (list below); do not merge or tag before |

- **1.0.17 (sender works after QR, auto-resume, fewer steps)**: released from `release/1.0.0` (merge `4b0c26f`). Was branch `fix-1.0.17` (from `release/1.0.0` at `afb8980`, = v1.0.16), PR into `release/1.0.0`. Not merged, not tagged. See "1.0.17 checklist" right below; it is updated on every push so the work can be continued from GitHub alone.

### 1.0.17 checklist (keep current on every push)

| # | Item | State |
|---|---|---|
| 0 | Branch, PR, version 1.0.17 (csproj, AssemblyInfo, README), this checklist | done |
| 1a | Trace the WebView2 send path and write down the root cause(s) of "not sending after the QR is scanned" | done (see "1.0.17: why sending failed after the QR scan") |
| 1b | One readiness probe (DOM + wa-js), re-inject on every reload, real ready signal with timeout and retries | done: `assets/wa/wa-probe.js`, `YajesPlus/WaReadiness.cs`, `YajesPlus/WaJs.cs` (`Watch`, `EnsureDetailedAsync`), `MainUC` calls `WaJs.Watch` |
| 1c | Init timer that never stops on a transient error; hidden account tabs initialised | done: `RunSingle.Ready.cs` `InitTickWebView2Async`, `RunGroup.Queue.cs` same for groups; QR shown by itself when signed out |
| 1d | Media/poll sending through wa-js with confirmation; old path only when wa-js cannot start | done (contacts): `RunSingle.Ready.cs` `SendWholeWithWaJsAsync` (text, image/video/document/voice note/audio, polls; waitForAck). Buttons, location, contact card, sticker, video note and group campaigns keep the vendor path |
| 1e | One-line AR/EN error instead of silent failure; hidden send diagnostics log | done: `SendDiagnostics.cs` (`send-diagnostics.log` in the app logs folder, numbers masked, no message text); `Problem` line on the run page |
| 1f | Tests: readiness state machine (C#), bridge page states (node), live signed-out WebView2 probe in CI (warning only) | done: `tools/tests/wa-readiness` (33 checks), `wa-bridge.test.js` (+22 checks), `UiShots walive` (hidden WhatsApp view on the real site, signed out; warning only, `ui-evidence/walive.json` + `walive.png`) |
| 2 | Auto-resume after QR (start while signed out, or sign-out mid-campaign) without extra clicks, never twice | in progress: done: `WaitUntilSignedInAsync` before each recipient (not yet marked sending, so never twice), `ICampaignRunEngine.WhatsAppWait/Problem`; `YajesForm.CampaignRun.RunTick` shows WhatsApp once and returns to the run page after the scan; run page states signin/elsewhere/offline + one-line problem (AR/EN) |
| 3 | Auto connect on start (saved session, background), auto sync once connected, reconnect after network loss/sleep, one status icon | done, untested on a real PC: `YajesForm.AutoConnect.cs` (30 s check, wake/network events, reload when stuck 90 s), `ToolHost.Park`, `MainUC.InitializeInBackground`. Only for an account with a saved session. Auto sync = recent chats cache only; contacts/groups import stays one tap because it changes campaign lists (owner decision) |
| 4 | Fewer inputs: defaults, one Advanced toggle, one primary action per screen | done by the flow changes: no Connect / Show WhatsApp / back / Start clicks around the QR scan; launch panel already keeps name, rotation, switching and safe mode under one "More options", pace has safe defaults (1.0.10/1.0.16). No feature removed |
| 5 | Release notes `docs/release-notes/1.0.17.md` (EN + AR), CI green, ui-evidence reviewed | done: run 50677148921 (`ac84060`) green, live check passed (hidden view, WhatsApp 2.3000.1060110199: wa-js 4 s, bridge 5 s, QR + signed out 10 s). Waiting for the owner's real test; do not merge or tag before |

- **1.0.16 (UI only, simpler screens)** on branch `ux-1.0.16`, PR #13 into `release/1.0.0`; see "1.0.16: simpler screens with icons" below. v1.0.15 is released from `release/1.0.0` (`a241123`).

- Shipped: **1.0.10** (tag `v1.0.10`, = `release/1.0.0` at `118b0ca`). 1.0.11 to 1.0.13 were integrated on work branches only (never tagged): `app-1.0.11` -> `ux-1.0.12` -> `ux-1.0.13` (`79d5ae0`).
- In progress: **1.0.14** on branch `rel-1.0.14` (created from `ux-1.0.13` at `79d5ae0`), pull request into `release/1.0.0`. Version is **1.0.15** in `YajesPlus.csproj`, `Properties/AssemblyInfo.cs` and the README badge (raised from 1.0.14 on 20 Dec for the "Not on WhatsApp" fix, because the owner's PC already has the 1.0.14 test build and the installer refuses the same version). Release notes: `docs/release-notes/1.0.15.md` (1.0.14 notes plus the fix). Every 1.0.14 plan item below is done; the branch waits for the owner's review, merge and tag. Release notes: `docs/release-notes/1.0.14.md`.
- Do not tag or publish from a work branch. A release is made by pushing the tag `v<version>` on the integrated branch; the workflow then publishes the GitHub release.

### 1.0.18: what only a real PC can confirm

1. Settings › Integrations › Connect Google: Google's page lists only the email and "files this app creates" and shows no "unverified" screen; the app comes to the front by itself; the tab says "Done — return to Yajes Plus".
2. Contacts › Google › Import, then Save, then a follow-up reminder: each asks Google once for that permission (the busy dialog says what to allow, Cancel works), then finishes; the second time nothing is asked. An account connected with 1.0.17 (all 6 permissions) is not asked again.
3. Untick the Contacts box on Google's page: the app says "Google didn't give permission for this. Try again and tick its box".
4. Overview › paste icon with numbers copied from Excel/WhatsApp: the dialog opens filled, the count is right, "N numbers added".
5. Settings › Sending › "Skip numbers already sent" off, then send the same campaign twice to the two test numbers: both runs deliver; with a number twice in one list it is sent once ("Same number again" in the log). Switch on again: numbers sent in the last 14 days are skipped as before.

### 1.0.18: Google return tab (why it can stay open)

Google sign-in must run in the user's real browser (Google refuses embedded WebView2 sign-in, `disallowed_useragent`). The app opens it with Windows (`Process.Start`), so no script opened that tab, and by the time Google sends it back to `http://127.0.0.1:<port>/` its history holds Google's pages. Chrome, Edge and Firefox only let `window.close()` close a tab a script opened or a tab with a single history entry, so the close attempt usually does nothing. A popup flow (a local page that `window.open`s Google) was rejected: a popup opened without a click is blocked, it needs an extra click, and Google's pages cut the link back to the opener (Cross-Origin-Opener-Policy), so the popup could not close itself either. Most reliable: the app comes to the front by itself as soon as the browser returns, and the tab says one honest line ("Done — return to Yajes Plus") with its title starting with a check mark.

### 1.0.17: what only the owner's PC can confirm (no WhatsApp account in CI)

1. Start a campaign while signed out: WhatsApp opens with the QR code; after the scan the campaign page comes back and sending starts by itself.
2. Text to the two test numbers arrives and shows "Sent"; a picture, a PDF, a voice note (.ogg) and a poll arrive (wa-js path); a message with buttons/location still goes through the old path.
3. Sign out from the phone (Linked devices) in the middle of a campaign: the page shows "Scan the QR code", the campaign continues after the scan, nobody gets a message twice.
4. Close and reopen the app: the status turns green by itself without opening WhatsApp; after sleep / Wi-Fi off and on it reconnects.
5. If anything fails, send `send-diagnostics.log` from the app's logs folder (each step, numbers shortened, no message text).

### 1.0.17: why sending failed after the QR scan

Traced on 20 Dec 2026 from the campaign page to the page scripts (vendor `lib/WPPHelper.dll` decompiled with ILSpy to read the scripts it runs), plus a live run of WhatsApp Web 2.3000.1060104176 (signed out) with the shipped `chatTemplate.csv` and wa-js 4.8.6. No owner log was available, so the order below is by how surely each one breaks the path, not a reproduction on the owner's PC.

1. **The campaign never saw "connected" after the scan (stuck on "Connecting").** `RunSingle.timerInitChecker_Tick` asked the vendor `WPPHelper.isWaInited` = `bool.Parse(ExecuteScriptAsync("document.body.contains(document.getElementById('side'))"))`. While the page is between two documents (navigation, the reload WhatsApp does around sign-in) the script answers `null`, `bool.Parse("null")` throws, and each throw added 1 to `retryAttempt`, which was never reset; the 5th throw stopped the timer for good (plus `Thread.Sleep(1000)` on the UI thread, and overlapping `async void` ticks). After that nothing ever started the campaign, even with the chats on screen.
2. **Two or more accounts: waited forever.** A tab's WhatsApp view is only created when the tab is visible (`MainUC.EnsureInitialized`), and the timer returned early while any chosen account had no view; the code that selects each tab was after that early return.
3. **"Signed in" was always true.** The vendor test `FMARK.isLoggedIn()` returns `Store.Contact.length >= 0`, which is true on the QR page too (checked live), and the fallback `typeof FMARK != 'undefined'` is also true. A campaign running while WhatsApp was signed out (scan not finished, or signed out in the middle) could not notice it.
4. **Unconfirmed sends marked "Sent".** wa-js was loaded only when the first message was about to go (10 s budget). Right after a scan WhatsApp is still loading the chats, so it often missed that budget and the message went through the vendor `FMARK.sendTextMessage`, which is fire-and-forget: the campaign showed "Sent" without any answer from WhatsApp. Images, video, documents, voice notes and polls always went that way.
5. **Slow per recipient.** Before every message `WPPHelper.findChatLongSync` polled `FMARK.getChat` for up to 25 s, twice.

What 1.0.17 does about each: see the checklist rows 1b to 1e and 2.

### 1.0.14 plan and progress (keep this list current on every push)

| # | Item | State |
|---|---|---|
| A1 | Main window refuses to run without a valid activation (not only the splash) | done: `LicenseSession.cs` (set only by a server-accepted check), `YajesForm.Activation.cs` (OnLoad gate), CI check `UiShots gate` -> `gate.json` |
| A2 | Activation page delay: measure before/after in CI, guard against regressions | done: 2.5 s -> 0.5 to 0.75 s (see "Activation screen timing"); CI fails when the middle of three starts is above 1.5 s or any one start is above 3 s |
| A3 | Quick filter dialog and old Settings window moved to the Web UI (AR + EN) | done: `GeneralSettings`, `About`, `BlockList` and `QuickFilter` windows deleted; block list in Settings > Sending; number check inside the campaign page with "Skip the check and send"; old entry points open the Settings page. See "Old windows moved in (A3)" |
| A4 | plus.yaajes.com terms/goodbye live; links consistent | done (see "Web addresses") |
| B1 | Local-first data audit; .NET 8 evaluation | done (decisions, no data move): data stays in `%ProgramData%\YajesPlus`; stay on .NET Framework 4.8 with a migration plan. See "Decisions (B1, B3, B6)" |
| B3 | Crash-safe sending queue (SQLite) + "Resume campaign" + tests; Hangfire evaluation | done: `SendQueue.cs`, `CampaignRunQueue.cs`, `RunSingle.Queue.cs`, `RunGroup.Queue.cs`; Resume / Discard on Overview and the campaign page (AR + EN); crash tests `tools/tests/send-queue` run in CI. Hangfire not adopted. See "Sending queue (B3)" |
| B6 | Velopack evaluation (must coexist with MSI + update.json); OV cloud signing step (SSL.com eSigner) that runs only when secrets exist | done: signing steps in `build-msi.yml`, skipped without the `ES_*` secrets (not yet run with a real certificate); Velopack deferred. See "Code signing (B6)" and "Decisions" |

Owner rules for this round: super light, modern, smart; never break what works today. Keep the current WhatsApp Web sending as the default (no WAHA/Baileys). Do not touch PRs #5 to #8, `store/msix`, `feat/*`, `dev/1.1.0`; no tag, no release publish, no repo visibility change. No Azure Artifact/Trusted Signing (not available to individuals in Saudi Arabia).

### Activation (A1, A2)

- `LicenseSession.IsActive` is the only "activated" flag. It is turned on only by `LicenseSession.Accept(result)` with a result the license server accepted (`LicenseControl.CheckLicenseFile` in the splash, `LicenseControl.CheckLicense` on the activation screen). `FrmSplash.CompletadoSucc` just reads it.
- `YajesForm.OnLoad` checks it before anything loads. Not active: it opens `ActivateOnline` (now without a splash argument); if that closes without a valid key, the window closes unseen (Load handlers, Shown, the Web UI, schedules and background services never run).
- CI: `UiShots.exe gate` opens the main window in-process without activation and checks: activation screen shown, main window never shown, workspace not loaded, main window closed after the activation screen was closed (`gate.json` in the `ui-evidence` artifact). `UiShots forms` (screenshots of the workspace) marks its own test process as activated through reflection; the shipped app has no such switch.

### Activation screen timing (A2)

Time from process start to "activation-ready" (page answered), real installed exe on the CI runner, from `ui-evidence/timings.md`:

| Build | Run | first start | 2nd | 3rd | Arabic |
|---|---|---|---|---|---|
| 1.0.11 (`app-1.0.11`, run 50495543031) | before | 2.59 s | 2.65 s | 2.48 s | 2.48 s |
| 1.0.13 (`ux-1.0.13`, run 50631623361) | after the host change | 0.53 s | 0.45 s | 0.48 s | 0.75 s |
| 1.0.14 (`rel-1.0.14` `3d1e56d`, run 50657819604) | activation lock in the main window | 0.74 s | 0.68 s | 0.66 s | 0.67 s |

The 2 s came from the page host `yajes.local`: ".local" names wait on a multicast name lookup before the first request. 1.0.13 serves the pages from `yajes.localhost` (never looked up) and prewarms the WebView2 environment during the splash. 1.0.14 keeps that and makes CI fail when the activation screen is slower than 1.5 s in the middle of three starts, or slower than 3 s in any one start (`ui-evidence.ps1 -ActivationLimit`). A single-start limit of 1.5 s failed once on a busy runner (run 50659239548: 0.57 s, 1.53 s, 0.62 s), which is noise; a real regression like the old `.local` lookup slows every start.

### Web addresses (A4)

All live and checked on 20 Dec 2026 (HTTP 200): https://plus.yaajes.com/terms/ (Arabic), https://plus.yaajes.com/en/terms/, https://plus.yaajes.com/goodbye/ (Arabic), https://plus.yaajes.com/en/goodbye/. `yaajes.com/p/terms` still redirects (302) to the Arabic terms page. The app uses only the plus.yaajes.com language pages, with the trailing "/" (no redirect):
- `YajesPlus/AppLinks.cs`: `TermsArabic`, `TermsEnglish`, `Goodbye`, `GoodbyeEnglish` (the one source).
- `WebUI/app.js` `termsUrl()` and `WebUI/activate.js` read `termsAr` / `termsEn` from `AppLinks.ForWeb()`; there is no separate `TERMS_URL` constant any more.
- Google sign-in privacy link: `YajesForm.Google.cs` uses `AppLinks.Terms(rtl)`.
- Installer: `Installer/make-wxs.ps1` reads `$GoodbyeUrl` from the `Goodbye` line of `AppLinks.cs` (Arabic page; it links to English).

### Old windows moved in (A3)

- Deleted: `GeneralSettings.cs/.resx` (old Settings window), `About.cs/.resx`, `BlockList.cs`, `QuickFilter.cs`. `YajesForm.OpenGeneralSettings()` and the old settings button open the Web UI Settings page; About is the Settings > About tab.
- Block list: Settings > Sending, card "Block list" (`app.js` `blockListCard`, bridge `blocklist.get` / `blocklist.save` in `YajesForm.BlockList.cs`). It reads and writes `Config.getBlocklistFile()`, the file the sending loop already uses, so existing lists carry over. Numbers are kept as digits only, without duplicates.
- Quick filter ("check numbers on WhatsApp before sending"): runs inside the campaign page. State `checking` with "{done} of {total} numbers checked", "Skip the check and send" (`campaign-run.skip-check`) and Stop. The engine exposes `Checking`, `CheckedCount`, `CheckTotal`, `SkipCheck()` (`ICampaignRunEngine`).
- One primary button per screen (`normalizePrimaries` in `app.js`) demotes extra primaries to secondary. Buttons marked `data-keep-primary` (Resume on an unfinished campaign) stay primary and demote the rest; before this fix the Resume buttons rendered white.
- CI screenshots of the remaining dialogs: `UiShots forms` now captures only `Progressbar` and `ManageAccounts` (the deleted windows no longer exist), and adds the `campaign-run` page with a seeded unfinished campaign.

### Sending queue (B3)

- File: `%LocalAppData%\YajesPlus\send-queue.db` (per Windows user, SQLite through the System.Data.SQLite already shipped; WAL, `synchronous=FULL`). Tables `campaigns` and `items`.
- Order of writes for each recipient: `pending` -> `sending` (committed before the message goes out, `attempts + 1`) -> `sent` / `failed` / `skipped` (committed after). A campaign is `active` until it finishes or the user stops it.
- After a crash, power cut or restart the campaign is still `active`: Overview and the campaign page show "Campaign not finished" with Resume and Discard (`send-queue.resume`, `send-queue.discard`, `state.interrupted` in `get-state`). Resume rebuilds the campaign from the saved model and sends only to `pending` recipients.
- A recipient left in `sending` may or may not have received the message, so on resume it becomes `interrupted` and is never sent again (shown as "Not sent again" in the results). This is the only way to promise "never send twice" with WhatsApp Web, which has no idempotency key.
- The queue is a safety net: if it cannot be written (disk full, no access) `CampaignRunQueue` switches itself off and the campaign sends exactly as before.
- Finished, stopped and discarded campaigns are pruned after a while; results stay in the app's campaign results.
- Tests: `tools/tests/send-queue` (net8.0 console, compiles `YajesPlus/SendQueue.cs` directly). A worker process "sends" by appending to a log and is hard-killed after marking `sending` and after delivery, plus random kills; each case resumes and checks: no target delivered twice, every target accounted for, paused campaigns survive, stopped campaigns are not offered. CI step "Send queue tests" writes the report into the job summary and fails the build on any failure.
- Not tested: a real WhatsApp send with a real account. The tests use a fake sender; the CI installer checks do not send messages.

### Code signing (B6)

- `build-msi.yml` signs `YajesPlus.exe`, `WaSender.exe` and then the MSI with SSL.com eSigner (`sslcom/esigner-codesign`, `batch_sign`, OV certificate in the cloud) and checks each signature with `Get-AuthenticodeSignature` (fails the build if not Valid).
- The steps run only when all four repository secrets exist: `ES_USERNAME`, `ES_PASSWORD`, `ES_CREDENTIAL_ID`, `ES_TOTP_SECRET`. Without them the build is unsigned exactly as before and shows a notice "Unsigned build". As of this round the secrets do not exist, so the signing steps have never run with a real certificate; the first signed run must be checked by hand (signature, SmartScreen, the installer tests still green).
- Azure Trusted Signing is not used (not available to individuals in Saudi Arabia).

### Decisions (B1, B3, B6)

- **Hangfire: not adopted.** Adds about 4 MB (Hangfire.Core plus a SQLite storage package and their dependencies) to a deliberately light app, a second SQLite database next to ours, a polling background server that keeps running while the app is open, and at-least-once job semantics: a job interrupted by a crash is run again, which can send a message twice. Our rule is never send twice. The ~360-line `SendQueue` gives exactly the needed behavior (write before send, mark interrupted, resume pending only) with no new dependency.
- **Velopack: deferred.** Installed copies update through the MSI + `update.json` (`ReleaseFeed.cs`). Moving to Velopack changes the install location and the update channel, so it needs a "bridge" release: one MSI release that installs Velopack's updater and moves users over, while `update.json` keeps working for anyone who skips it. Plan before adopting: (1) a test release on a separate test feed, installed over 1.0.14 on a clean runner; (2) check upgrade from MSI, data kept in `%ProgramData%\YajesPlus`, uninstall clean, Start menu and Run entries; (3) only then ship the bridge release. Not worth the risk in 1.0.14.
- **Data stays in `%ProgramData%\YajesPlus`** (superseded in 1.0.22: the owner decided to move it; see "1.0.22: user data moves to %LOCALAPPDATA%"). The folder name and the `SysFiles` layout come from the closed vendor libraries (`Models.dll` / `ProjectCommon.dll`, `WASender.Config`), which the app cannot change without rewriting them. The folder is already locked to the current user, SYSTEM and Administrators (`Program.TightenDataFolderPermissions`). Moving it to `%LocalAppData%` (per user) is an owner decision because it changes where existing customers' data lives and needs a one-time migration. New 1.0.14 data that is per user (the sending queue) is in `%LocalAppData%\YajesPlus`.
- **Stay on .NET Framework 4.8.** `RunSingle.cs` / `RunGroup.cs` use `System.Web`, and the closed libraries (`Models.dll`, `ProjectCommon.dll`, `WPPHelper.dll`, `SystemTask.Tacked.dll`, MaterialSkin, AeroWizard, TradeWright.TabControlExtra) target .NET Framework. 4.8 ships with every supported Windows, so the MSI needs no runtime. Migration plan to .NET 8: (1) replace `System.Web` uses (`HttpUtility` -> `System.Net.WebUtility`); (2) replace or rewrite the closed libraries behind interfaces, starting with the sending path already isolated by `ICampaignRunEngine`; (3) drop MaterialSkin/AeroWizard as the last old windows move to the Web UI; (4) multi-target `net48;net8.0-windows` and run the same CI installer tests on both; (5) switch the MSI to a .NET 8 build only after three green runs.

### 1.0.14 CI runs

All `workflow_dispatch` on `rel-1.0.14`.

| Run | Commit | Result | Notes |
|---|---|---|---|
| 50656101159 | `42083b5` | failure | Only "Real window screenshots": the gate check read the WinForms `Visible` flag, which is already true while the window is loading, and reported the main window as shown. Fixed in `UiShots gate` (checks that Windows really lists the window). |
| 50657819604 | `3d1e56d` | success | 62/62 installer checks, send queue tests 5/5, gate passed, screenshots include the campaign page with Resume in primary style. Evidence in the `ui-evidence` and `installer-test-logs` artifacts. |
| 50659105389 | `7536b71` | success | Docs-only commit after `3d1e56d`. |
| 50659114106, 50659122471 | `8296f1e` | success, success | Docs-only commit. |
| 50659239548 | `8296f1e` | failure | Only the activation time guard: one of three starts took 1.53 s (others 0.57 s and 0.62 s) while four runs shared the runners. Guard changed to the middle of three starts (1.5 s) plus 3 s for any one start. |

The three consecutive green runs on the final head (this commit) are listed in the 1.0.14 pull request, because a commit cannot contain the ids of the runs made on it.

## WhatsApp number check and sending (1.0.15)

**Root cause.** The campaign checks every number before sending ("Skip numbers not on WhatsApp", on by default). For the WhatsApp window (WebView2) that check is the vendor library: `WPPHelper.validateNumber_ThreeSync` (closed `lib/WPPHelper.dll`) runs `FMARK.checkNumberStatus(...)` from `assets/chatTemplate.csv`, and marks the number "not on WhatsApp" for any answer other than `true`. `FMARK.checkListNumbers` builds a WhatsApp "USync" query and calls `asyncQuery.withStatusProtocol()`. Current WhatsApp Web (2.3000.1060104176, checked live on 20 Dec 2026) renamed that method to `withTextStatusProtocol`, so the call throws, `checkNumberStatus` catches it and returns `false` in 0 ms, and every number became "Not on WhatsApp" without WhatsApp ever being asked. Nothing in the app's own code changed: the same check ran in 1.0.10 to 1.0.13 (old Quick filter window, `NumberFilter.cs`), so it broke for every version the day WhatsApp Web shipped the rename. A second weakness: the vendor text send (`FMARK.sendTextMessage`) is fire-and-forget and the campaign marked every recipient "Sent" without any confirmation.

Evidence: `tools/tests/wa-bridge/wa-bridge.test.js` reproduces it (the old `chatTemplate.csv` fails 3 checks with "asyncQuery.withStatusProtocol is not a function"); a live run against web.whatsapp.com (signed out, QR page) showed the old `FMARK.checkListNumbers` throwing that exact error and `FMARK.checkNumberStatus` returning `false` in 0 ms, while the patched one gets past building the query, and wa-js 4.8.6 loads next to FMARK in about 1 s.

**Fix.**
- `assets/wa/wppconnect-wa.js`: WPPConnect wa-js v4.8.6 (Apache-2.0, `assets/wa/LICENSE-wa-js.txt`), the official release file, the same version the owner's Umal.ai extension 0.5.6 uses on his PC. Shipped in `wa\` next to the exe.
- `assets/wa/wa-bridge.js`: small page script. `check(number)` -> `yes` / `no` / `unknown` through `WPP.contact.queryExists`; only `no` (WhatsApp says no account) is "Not on WhatsApp"; not loaded, signed out, timeout (15 s) or error are `unknown`. `sendText` checks, then `WPP.chat.sendTextMessage(wid, text, {createChat: true})` and returns the message id. Answers go through `run(key)` / `take(key)` polling, never through `postMessage` (the vendor's `injectScript` takes the first web message of the page, which can be someone else's).
- `YajesPlus/WaJs.cs` (injects wa-js and the bridge into the sending account's WebView2 on demand, waits up to 20 s for "ready") and `YajesPlus/WaJsResult.cs` (reads the answers; unit tested).
- `RunSingle.Queue.cs` `CheckNumbersAsync`: the WebView2 check uses wa-js on the account that sends (`SendingViews()`, not whichever tab is selected). Unknown -> sent to (its send checks again). If wa-js cannot load, the check is skipped (campaign sends as with "Skip the check and send") instead of failing everyone. Selenium (browser type 1) keeps the vendor path, now working through the `chatTemplate.csv` patch.
- `RunSingle.cs` `SendTextWithWaJs`: plain text messages (no buttons) go through wa-js. Sent -> Sent; no account -> "Not on WhatsApp"; failure before anything reached WhatsApp -> the old FMARK path; failure after the send started -> Failed, never sent again (the "never send twice" rule). Media, polls, buttons, location and contact cards still use the vendor path unchanged.
- `assets/chatTemplate.csv`: `FMARK.checkListNumbers` and `FMARK.checkNumberStatus3` call only the USync protocols the page has (`withTextStatusProtocol` or the old `withStatusProtocol`). This also fixes the other tools that use the vendor check (Number filter, add members).
- CI: step "WhatsApp number check and sending tests" (node `wa-bridge.test.js`: 29 checks for page states: chat loaded, no account, wa-js missing, still loading, slow load, signed out, timeout, error, group ids, send ok / no account / failing, run/take, double injection, vendor query on old and current WhatsApp Web; plus `wa-result-tests.csproj`, 14 checks). Build output and installed folder must contain `wa\wppconnect-wa.js` and `wa\wa-bridge.js`.

**Only the owner's PC can confirm** (no WhatsApp account in CI): a real send to the two test numbers, the check answering "yes" for them and "no" for a number without WhatsApp, text with a link (preview), and that media/poll messages still go through the vendor path. If something fails, the app log (`Logger("RunSingle")`) now says "Number check: no answer for ..." or "WhatsApp Web helper not ready ...".

## 1.0.16: simpler screens with icons (UI only)

Branch `ux-1.0.16` from `release/1.0.0` at `a241123` (v1.0.15), PR #13 into `release/1.0.0`. Not merged, not tagged. Version 1.0.16, notes `docs/release-notes/1.0.16.md`. Only `YajesPlus/WebUI/` changed (plus version and docs): no change to sending, activation, queue, update or installer logic, no new dependency (inline SVG icons only). Every bridge command, `data-action`, element id and the selectors UiShots uses (`.sidebar-collapse`, `.lang-switch [data-lang]`, `[data-settings-tab]`, modal close) are unchanged.

How it works (all in `app.js` + `ux16.css` loaded last + `i18n-ux16.js`):
- `tip(text)` (also `YAJES.ui.tip`): info icon, `tabindex=0`, `aria-label` and `data-tip` = the same translated text; the existing tooltip shows it on hover and now also on keyboard focus.
- `header(title, subtitle)`: the page subtitle is an info icon after the title (every page and tool page uses it).
- `settingRow` / `settingsCard`: descriptions become info icons; a row marked `keep-desc` keeps its text (Settings > About version/update status).
- `iconOnlyButtons()` (runs with `normalizePrimaries` on every DOM change): secondary buttons in a page header and ghost buttons in `.list-actions` / `.toolbar` show only their icon. The words are wrapped in `.ux-label` (hidden by CSS, not removed), copied to `aria-label` and shown as tooltip. Primary buttons, buttons whose action ends in start/stop/toggle/new/scan/add/launch/resume/run, `data-keep-label` buttons and dialogs keep their words.
- `textTips()`: on tool pages, the one-line explanation right under a section title (`h2 + p`, `h3 + p`) becomes an info icon on the title; the line gets class `ux-tipped` (hidden, still in the DOM, so page code that rewrites it keeps working and the icon follows the new text). Not applied to lines with digits, links or controls, to empty states, dialogs, tables, the phone preview, or anything inside a warning / unavailable / resume / notice container.

Per screen:
- Shell: sidebar tagline and group captions hidden (thin divider between groups), breadcrumb hidden (it repeated the page title), search button is the icon + `Ctrl K` (label kept as aria-label). Guide button ("شرح"/Guide) is a "?" icon with tooltip.
- Overview: no subtitle; WhatsApp status, contact/group counts and the 4 shortcuts merged into one side card (the separate "Shortcuts" card is gone, its title is the group's aria-label); setup steps hidden when every step is done.
- Contacts: subtitle -> info icon; Open WhatsApp, Template, Export, Paste and Google are icon buttons with tooltips (Template uses a file icon so it no longer shares the download icon with Export).
- Compose: subtitle -> info; Buttons / Save template are icon buttons (new "buttons" icon instead of "+"); the "connected" pill shows only when WhatsApp is not connected; the duplicate "Open campaign" button at the bottom removed (the primary one in the header stays); delivery note -> info icon next to Audience; B/I/S/mono format buttons have translated tooltips (were English only).
- Campaigns: checklist card hidden once contacts, message and connection are all ready; messages / status / launch descriptions -> info icons; the "add an account" warning no longer repeats under the Add account button.
- Tools: each card opens its tool (the category tag and "Open" line removed; the card's open button keeps its aria-label "Open <tool>").
- Accounts: intro line -> info icon on "Your accounts".
- Settings (all tabs): card and row descriptions -> info icons; About keeps the version and update status text.
- Saved numbers: Export uses a file icon, Google export shows the Google logo (were both "download").
- Every tool page (warm-up, group warm-up, broadcast/campaign studio, safety, group finder/joiner/links, add members, create groups, check links, active members, save contacts, chat export, poll results, Google sync, social finder, group members, AI reply): page subtitle and section explanations -> info icons; header secondary buttons -> icon buttons. Leads keeps its "Maps search not available" warning and empty-state text; the campaign page keeps the "Campaigns not finished" text.

Nothing removed: every button, setting and page is still there; only words moved into tooltips/aria-labels. Not changed: `activate.html/js` (activation screen), dialogs/modals, the WinForms windows.

Local check before CI: `work/harness` (outside the repo) renders all 36 routes + 6 settings tabs in Arabic and English with a mocked bridge: no page errors, no horizontal overflow, every icon-only button has an aria-label, no two icon buttons in one group share an icon with different meanings.

## HANDOFF 1.0.28 (compliance, branch hark/1.0.28-compliance)

State: PR into `release/1.0.0`, merged only after CI is fully green. Not tagged, not released (`docs/release-notes/1.0.28.prerelease` makes the release job publish it as a pre-release when it is tagged later). Version 1.0.28 (csproj, AssemblyInfo, README). Notes `docs/release-notes/1.0.28.md` (EN + AR).

What it does and where:
- **Opt-out keywords** (`YajesPlus/Contacts/OptOut.cs` `OptOutKeywords`, pure): a reply is a request to stop only when it is short (<= 80 characters, <= 8 words) and made only of a stop keyword (STOP, UNSUBSCRIBE / unsub, إلغاء, إيقاف / ايقاف, توقف / توقفوا, لا ترسل / لاترسل) plus polite filler (please, me, messages, الاشتراك, الرسائل, لو سمحت, عن الإرسال ...). Arabic is folded first (diacritics, tatweel, direction marks removed; أ إ آ ٱ -> ا, ى ی ئ -> ي, ة -> ه, ؤ -> و; Arabic-Indic digits), case-insensitive. "الغاء الطلب", "I want to cancel my order", "don't stop", "stop by our shop", "لا ترسل المندوب اليوم" never match.
- **Inbox hook** (`YajesForm.Inbox.cs` `InboxProcessMessageCoreAsync`): every one-to-one incoming message (realtime hook and the 5 s unread poll both end here) is checked before any auto / AI reply, whether auto reply is on or not; a match calls `ComplianceRecordReplyOptOut` (`YajesForm.Compliance.cs`) which writes the phone key and, for a chat WhatsApp shows by linked id, the `lid:` key too, with source `reply` and the keyword; no automatic reply is sent to it; a toast tells the user. Groups are never opted out. Limitation: only the WhatsApp windows the inbox already watches are read (the auto-reply account in the multi-account container, plus open account windows), same as auto reply.
- **Opt-out list** (`ContactStore`, contacts.db): new tables `opt_outs (key, at, source, detail)` and `opt_out_log (id, key, action out / out-again / in / in-again, at, source, detail)` (created in place; kept to the last 5000 log rows). Keys from `OptOutKeys.Key`: E.164 digits for any written form (05.., 5.., +966.., 00966.., ..@c.us, Arabic digits) or `lid:<digits>`. `SetOptOut(number, optOut, source, detail)` keeps `contacts.opt_out` in step (smart lists and Store edition keep working); the old two-argument `SetOptOut` logs as `manual`; a store from before 1.0.28 with `opt_out = 1` rows is carried onto the list at open. Store edition opt-outs now log as `store`.
- **Every send path** asks `YajesForm.SendExclusionsCurrent()` (opt-out list + BlockList.txt, cached, rebuilt after any change in the app and at least every 30 s; if contacts.db can't be read it keeps the last list instead of sending to everyone): both contact send loops of `RunSingle.cs` (WebView2 and Selenium; was exact text match on BlockList.txt only), the review before Start (`YajesForm.Launch19.cs`, counts them as "opted out"), Broadcast studio (`YajesForm.Broadcast.cs`, logged "asked to stop messages" / "on the block list"). The block list now also matches 05.. against 9665.. (exact digits still match). Excluded recipients get `BlockListed_Ignored`, which the ledger treats as permanent (never retried). Group campaigns, warm-up and Test to me are not affected (not customers).
- **Contacts UI** (`contacts-plus.js`, `contacts-view.rows` row item 8: 1 asked to stop, 2 block list): red badge in Status, a shield button per row (stop / allow again, allow asks first), Stop / Allow buttons in the selection bar, status filter "Asked to stop", health line counts them. Bridge `optout.set` (source `contacts`). Also fixed: name search in Contacts found nobody since 1.0.27 (the search cache used row item 6, which became the source column).
- **Settings > Sending** card "Customers who asked to stop" (`WebUI/compliance.js`, `compliance.state` / `compliance.save` / `optout.list` / `optout.set`): stop-on-reply switch (on), stop line switch (on), own stop line (must name a stop keyword, <= 200 characters), the list with source, keyword and time and "Allow again", add numbers by hand, history. Settings file `SysFiles\compliance.json`.
- **Stop line** (`OptOutLine`): "للإيقاف أرسل: إلغاء" for a message with Arabic letters, "To stop these messages, reply STOP" otherwise, or the user's own line; added on its own paragraph to every non-empty campaign text in `BuildSingleCampaignModel` (start, schedule, review, Test to me) and to Broadcast studio messages to people; never twice (a message that already ends with a stop instruction is left alone).
- **Templates** (`YajesPlus/Contacts/OccasionTemplates.cs`, listed first by `TemplateBuiltins`): Ramadan, Eid al-Fitr, Eid al-Adha, Saudi National Day (23 Sep), Founding Day (22 Feb), New offer, Appointment reminder, Arabic + English, each ending with the stop line. Ids `builtin-<lang>-occasion-*`.
- **Backup / restore** (`YajesPlus/Backup/BackupArchive.cs`, Settings > Advanced card, `backup.create` / `backup.pick` / `backup.restore`): a `.yajesbackup` zip with `manifest.json` (app, format 1, version, UTC time, size + SHA-256 per file) and contacts.db (SQLite online backup, so it is consistent while in use; holds contacts, opt-out list and log), contact-lists.json, templates.json, auto-numbers.json, compliance.json, safety.json, inbox.json, saved-views.json, the auto-reply rules, the general settings file and the block list. Never WhatsApp sessions, licence, google.dat or ai-reply.json (keys). Restore refuses before touching anything: not a zip, no / bad manifest, another app, newer format, empty, a name not on the list (also `../`), duplicates, missing entry, size or hash mismatch, JSON that doesn't parse, a database that fails `integrity_check`. Then it writes a backup of the current data to `Documents\Yajes Plus\Backups\before-restore-<time>.yajesbackup`, restores each file atomically (contacts.db through the SQLite backup API into the live WAL database), stops the contacts list from writing over it, and restarts Yajes Plus (refused while a campaign runs). Files the backup doesn't have are left as they are.

Tests (CI step "Opt-out, stop line and backup tests"):
- `tools/tests/opt-out` (pure, 214 checks): requests to stop in many forms (Arabic letter forms, diacritics, tatweel, RTL marks, filler) and normal sentences that must not match (cancel the order, don't stop, stop by, لا ترسل المندوب ...); keys for every number form, linked ids, groups; exclusions (opt-out + block list, 05 vs 9665, lid); a campaign in miniature; source checks that both RunSingle loops, the review, Broadcast, the inbox (before any auto reply, one-to-one only) and the contacts rows use them; the stop line (Arabic / English / custom / never twice / switched off / attachment only); the seven templates (stop line, variables, category, no bulk / spam / mass / blast / unlimited wording); wording of compliance.js and the release notes.
- `tools/tests/backup` (System.Data.SQLite, 79 checks): opt-out list in contacts.db (forms, repeat, non-contacts, lid, groups refused, log with time / source / keyword, allow again, old `opt_out` column carried over, survives reopening) and the exclusions read from it; backup round trip (7 files, missing files left out, restore puts everything back incl. the opt-out log and an Arabic BOM file, the restored WAL database keeps working, the before-restore backup holds the state just before, restore into an empty folder); 14 kinds of bad file refused with nothing changed and no safety backup made.
- `tools/tests/bridge-commands`: the 8 new commands are sent by the Web UI and handled by `YajesForm.Compliance.cs`. `tools/tests/contact-store` links `OptOut.cs` (ContactStore uses it); the Mac engine links it too.

Only a real PC can confirm (1.0.28), with 1.0.27 installed and a linked WhatsApp account, two test numbers of your own:
1. From test number A, reply "إلغاء" (then from B "STOP please") to a campaign message: a toast says they asked to stop; Settings > Sending lists them with "WhatsApp reply" and the word; no auto reply was sent to them.
2. Reply "أبي إلغاء الطلب" from B: nothing happens (not a stop request).
3. Contacts: A shows "Asked to stop"; the filter "Asked to stop" lists them; the shield button allows them again after the question; select two contacts and use Stop messages / Allow messages.
4. Start a campaign to A, B and a third number while A is opted out: the review counts A as opted out; A gets nothing; the run shows A as skipped; nobody is sent twice. Same with A written as 05.. in one list and 9665.. in another.
5. The message that arrives ends with "للإيقاف أرسل: إلغاء" (Arabic text) or "To stop these messages, reply STOP" (English text), once; switch the stop line off in Settings > Sending and it is gone; an own line is used when saved.
6. Templates: the seven occasion templates are first, in Arabic and English, with the stop line.
7. Settings > Advanced > Make a backup: a `.yajesbackup` file is saved; on the same PC change some contacts and a template, then Restore a backup: the question shows the date and file count; the app restarts with the old contacts, lists, templates, opt-out list and settings; `Documents\Yajes Plus\Backups\before-restore-*.yajesbackup` exists. Try a renamed .zip / a text file: "This isn't a Yajes Plus backup file. Nothing was changed."
8. Restore on a second PC (or Windows user) with a fresh install: everything comes back, WhatsApp still needs its own QR scan (sessions are not in the backup).

## HANDOFF 1.0.30 (free 3-day trial)

Owner's decision (26 Dec 2026): activation key price keeps changing, so no fixed price anywhere; **every device gets an automatic full-feature trial of 3 days**, no key, no sign-up. Before 1.0.30 the full app had no trial at all (a key was needed from the first start) and the Store edition only had the 25-a-day free mode.

What it does:
- **Full app (MSI / ZIP):** the first start on a device starts the trial; while it runs the splash opens the workspace without a key (`FrmSplash`: `valid || Edition.Store || trial`; `LicenseSession.CanOpenWorkspace` includes it, so `YajesForm.OnLoad` lets it through; the Maps helper `--maps-*` accepts it too). The top bar shows a chip "Free trial: 2 days left" / "تجربة مجانية: متبقٍ يومان" (last day in hours; `app.js` `renderTrialChip`, keys `trial.*` in `i18n-ux26.js`, CSS in `ux26.css`); clicking it opens the activation screen (`license.activate`, `YajesForm.WebBridge.cs` `ShowLicenseActivation`). After 3 days the next start shows the activation screen as before (a trial that ends while the app is open lets that session finish). Once a key is accepted the chip is hidden.
- **Store edition:** during the trial `StoreUnlocked` (no daily cap) is true (`TrialLogic.StoreNoDailyCap(key, trial)`); `unlocked` in the state now means "a key", `noDailyCap` and `trial` are new. The side panel shows "Free trial: N days left on this device, no daily cap", Settings › Activation and Help explain it, and after the trial "Your free 3-day trial has ended. Free mode: 25 messages a day …". Consent, opt-out, one chat at a time and the user pressing Send are unchanged.
- **Activation screen** (`activate.js`): during the trial "Free trial on this device: N left … No key is needed until it ends" + "Continue the free trial"; after it "Your free 3-day trial on this device has ended …" (Store wording: free mode continues with 25 a day).

How it is kept (`YajesPlus/TrialLogic.cs` pure rules, `YajesPlus/TrialClock.cs` storage):
- Record `v1|startTicks|lastSeenTicks|HMAC-SHA256` signed with the device id (a SHA-256 of the Windows machine id `HKLM\SOFTWARE\Microsoft\Cryptography\MachineGuid`, 64-bit view; a registry read. The licence check's hardware id `GetHWID` was used first, but its two WMI queries added ~1.1 s before the activation screen in CI). No network call is added (the trial is read in the start-up licence task before `CheckLicenseFile`).
- Two copies: `%LocalAppData%\WASenderOriginalLic\trial.dat` (next to the licence; MSI uninstall keeps it) and `HKCU\Software\Yajes\Device` value `t` (a key the MSI never touches). The earliest valid start wins and a missing copy is written back, so deleting one copy or reinstalling does not restart the trial. A changed / copied / foreign record counts as ended (`Tampered`); the clock set back more than a day before the start or the last seen time counts as ended (`ClockBack`).
- Store edition runs packaged: Windows keeps both copies inside the package's private data, so the trial survives Store updates but **is removed on uninstall** (reinstalling the Store app gives a new trial; writing outside the package would be a certification risk). If the MSI app ran on the same PC first, its record is visible to the package and is used.
- `TrialClock.EndForTests()` (internal, only shortens) is used by CI.

Tests: `tools/tests/trial` (CI step "Free trial tests": day 0, day 2.9, day 3 / 3.0001 / 4 / 30 fallback (full app needs a key, Store sending locked), key entered, edited / copied / garbage / clock-back records, earliest start wins, source checks, wording); `tools/webui-check/store-check.py` (days left in the side panel, Help / Settings text, the trial-ended state shows the 25-a-day allowance); `tools/uishots` `trial` (ui-evidence: on the runner the trial is active with 1-3 days left and the workspace is allowed, the record is in the file and HKCU; after `EndForTests` the workspace is not allowed; then the activation timings / gate run as before; `trial.json`).

Real-PC check (1.0.30): fresh PC (or delete both copies): first start opens the workspace with no key and the chip says 3 days; set the clock forward 3 days + restart: activation screen "trial has ended"; set the clock back: still ended; uninstall + reinstall MSI: still ended; enter a key: chip gone. Store edition: 30 assisted sends on day 0 are not stopped; after the trial the 26th message of the day is refused; a key lifts it.

Not changed: Mac (`mac/`, own licence code) has no trial yet.

## HANDOFF Store edition (branch hark/store-edition, PR #41)

**What it is.** The Microsoft Store version of Yajes Plus, built from the same source with `dotnet build YajesPlus.csproj -c Release -p:StoreEdition=true` (compile constant `STORE_EDITION`, `YajesPlus/Store/Edition.cs`). It sends only in ways a Store reviewer and WhatsApp's terms accept: **assisted send** (the app opens WhatsApp's own click-to-chat link, `whatsapp://send` or `wa.me`, with the message typed in; the user presses Send) and the official **WhatsApp Business Cloud API** with the user's own Meta Phone number ID + token (DPAPI). Consent book (who agreed, and the source), opt-out list always honoured, opt-out line on each text, 3-day full trial, then sending locked on every path until an activation key from the developer is entered (1.0.32; earlier builds had a free daily allowance). Page: `WebUI/store.html/js/css`, Arabic first.

**What is left out of it** (gated in code and files left out of the build): WhatsApp Web automation (no injected scripts, no auto-send, no multi-account rotation/warm-up), inbox / auto-reply / AI reply / broadcast engine, Google Maps engine and leads, ChromeDriver and every Selenium tool, Google account, in-app updater, Windows start-up entry, the vendor `ScheduleChecker.exe`/`WaSender.exe`. The bridge only runs `store.*` and a short allow list (`StoreAllowedCommands`).

**Numbers.** Every Store number goes through `StoreLogic.NormalizePhone`, which reads ids the same way as the 1.0.27 hotfix (`Contacts/WaJid.cs`): `...@c.us` / `...:N@s.whatsapp.net` give the number; a linked id (`@lid`, `lid:`, or 14-15 digits no numbering plan uses), a group, a broadcast list or a channel is never treated as a phone number (counted "invalid", never opened or sent).

**MSI unchanged.** The MSI job builds without `StoreEdition`: `Edition.Store` is the constant `false`, so every `if (Edition.Store)` branch is dead code there; `AppPaths.LocalRoot` keeps `%LocalAppData%\YajesPlus` (the package-private path exists only under `#if STORE_EDITION`); `store.html/js/css` are excluded from the MSI's WebUI copy; every WhatsApp Web file keeps `Condition="'$(StoreEdition)' != 'true'"`. The Store C# files (`Store/*.cs`, `YajesForm.StoreEdition.cs`) are compiled into the MSI's `YajesPlus.exe` but unreachable. PR #41 compares the MSI installer tests and file list with `release/1.0.0`.

**Website & support (26 Dec 2026).** Store edition only: a small "Website & support" / "الموقع والدعم" button on Home, a new **Help** page (how it works, consent reminder, support card) and a support card under Settings › About. "Open the website" sends `store.open-link` with `https://plus.yaajes.com/` (`StoreLogic.SupportSite`), "Email us" with `mailto:help@yaajes.com` (`StoreLogic.SupportEmail`, the support address in `AppLinks`); `StoreLogic.ExternalLink` decides what may open (https on our own and Meta / Microsoft help hosts, mail only to exactly the support address). The "open chats in the browser" option is now worded "WhatsApp in the browser" / "Open in the browser". Tests: `tools/tests/store-edition` (link rules, the three entries, the URL, and no QR / WhatsApp Web / unofficial / Maps / full-version wording in any Store text or Store C# string) and `store-check.py` (clicks each entry, checks the URL sent). The full app (MSI / ZIP, `index.html`) is unchanged. Shipped as version 1.0.29 (Partner Center already had a 1.0.28.0 package).

**Data.** Packaged Store edition: `%LocalAppData%\Packages\<family name>\LocalState\YajesPlus` (package-private, removed on uninstall; no `unvirtualizedResources`).

**Tests.** `tools/tests/store-edition` (consent plan, opt-out line, click-to-chat links, free allowance, Cloud API payloads, WaJid numbers, source gates, listing wording), `tools/webui-check/store-check.py` (every Store screen AR + EN), `Installer/msix/test-store-msix.ps1` (installs the package on a clean runner and checks the gates).

**Owner steps in Partner Center** (details EN + AR in `docs/MICROSOFT-STORE.md`; listing text in `docs/store/LISTING.md`; reviewer notes and `runFullTrust` justification in `docs/store/REVIEWER-NOTES.md`):
1. Register at <https://partner.microsoft.com/dashboard> (free). Apps and games › New product › **MSIX or PWA app** › reserve **Yajes Plus**, then Manage app names › reserve **ياجس بلس**.
2. Product management › **Product identity** → GitHub repo › Settings › Secrets and variables › Actions:
   - Variables: `STORE_EDITION_IDENTITY_NAME` (Package/Identity/Name), `STORE_EDITION_PUBLISHER` (Package/Identity/Publisher, starts `CN=`), `STORE_EDITION_PUBLISHER_DISPLAY_NAME` (Package/Properties/PublisherDisplayName).
   - Secret: `STORE_EDITION_APP_ID` (Store ID, 12 characters starting with 9).
3. Re-run "Build Yajes Plus" on `release/1.0.0` (or the next tag) so `YajesPlus-Store-<version>.msixupload` carries the real identity (until then it has a local test identity the Store rejects).
4. First submission by hand: Pricing Free · Category Business · privacy URL <https://plus.yaajes.com/en/privacy/> · personal info: Yes · age questionnaire · upload the `.msixupload` · listings EN + AR from `docs/store/LISTING.md` with screenshots of the Store page only (no WhatsApp logo, no green WhatsApp colours, no screenshots of WhatsApp) · Notes for certification + Restricted capabilities from `docs/store/REVIEWER-NOTES.md` · Submit. No activation key is needed for review.
5. Optional, for automatic submissions on later non-pre-release tags (`store-submit.yml`): Microsoft Entra app with role Manager, then secrets `PARTNER_CENTER_TENANT_ID`, `PARTNER_CENTER_CLIENT_ID`, `PARTNER_CENTER_CLIENT_SECRET`, `PARTNER_CENTER_SELLER_ID` (plus `STORE_EDITION_APP_ID`). Without them the job only writes a notice.

**Real-PC check before the first submission:** assisted send to two of your own numbers with WhatsApp for Windows and with wa.me; the opt-out line; "Asked to stop"; Cloud API test number (text inside 24 h and the `hello_world` template); after the trial (or with the trial ended) every send refused with the trial-ended screen; a key unlocking sending; uninstall removes the data.

**Certification risks:** see "Remaining certification risks" in `docs/MICROSOFT-STORE.md` (WhatsApp brand/IP, assisted send read as mass messaging, Cloud API not testable by reviewers, vendor DLLs still shipped with WhatsApp Web strings inside, data deleted on uninstall, reminders only while open).

## HANDOFF 1.0.28 (branch hark/1.0.28, PR #48) — what changed and the real-PC checklist

Integration of five streams, each first a draft PR into `release/1.0.0` from `8a1f0a1`: engine #43, mac #44, audit #45, design #46, perf #47 (closed in favour of PR #48). Numbers and findings: `docs/AUDIT-1.0.28.md`.

- **Perf** (#47): `pages/leads.js`, `leads-import.js`, `pages/campaign-run.js` load on first use or when the window is idle (`app.js` `LAZY_PAGES` / `LAZY_DEPS`; Maps and run progress that arrive earlier are queued and handed over in order). State pushes redraw once per frame; side and top bar are written only when they change; long lists (Contacts, Maps leads) redraw in blocks of 12 rows; search boxes are debounced (120-150 ms). C#: `YajesForm.WebBridge.cs` `WebStateListsUnchanged` — a state push whose contacts, groups and recent chats did not change sends `listsSame: true` instead of the lists; `ready` and `get-state` always send them. CI: `tools/webui-check/lazy-check.py` (in the Web UI check step).
- **Design** (#46): search + Select all in account, group and template pickers; searchable long dropdowns (`data-pk-combo`, 5+ options, or any select with 12+); loading placeholders and next-step empty states; WCAG AA contrast light + dark; audit fixes F4-F8, F10-F13, F17, F18; unused `ccAccountsCard` / `ccWarmCard` / `ccAllSettingsCard` removed.
- **Engine** (#43): pending per sending account on the run page (`AccountRotation.PendingByAccount`); inbox hook accepts number-saving messages only from `https://web.whatsapp.com`; AI key and proxy passwords saved in plain text by older versions are DPAPI-protected at load.
- **Audit** (#45): `tools/webui-check/perf.py` + `perf-budget.json` (CI speed budget, tightened at integration to ~15 % above the 1.0.28 sizes), `design-audit.py`, 142 fresh screenshots.
- **Mac** (#44): Windows 1.0.26/1.0.27 parity (smart lists, contacts restore, no double send, plain errors, report CSV). Mac version 1.0.28 (`mac/Directory.Build.props`).
- Integration: file-type error in `YajesForm.FileImport.cs` no longer says "JSON" (app.js `plainError` hid any message with that word as technical).

Real-PC checklist (pre-release until every line passes on a real Windows PC with real WhatsApp accounts):
1. Install YajesPlus-1.0.28.msi over 1.0.27; licence, contacts, lists and history are all there. Note how long the window takes from double-click to the drawn Home (WebView2 start-up) and compare with 1.0.27 on the same PC.
2. **Several numbers, pending counts:** start a campaign from two or more WhatsApp numbers. Each number's chip shows "{n} still to send" / "متبقٍ للإرسال {n}"; the counts go down as messages go out; sign one number out mid-run: its share moves to another chosen number and the counts follow.
3. **Inbox hook origin:** with WhatsApp Web connected, incoming chats still save their numbers (inbox, saved numbers) as in 1.0.27. Nothing else changes.
4. **DPAPI upgrade:** on a PC that had a proxy password and an AI reply key saved by 1.0.27 or older, after the update the proxy still connects and AI reply still answers (keys not lost, not asked again). `settings`/proxy files no longer hold them in plain text.
5. **Searchable dropdowns in WebView2:** on Templates, Groups, time / time zone selects: open with the mouse, type to filter, pick with the mouse; then with the keyboard only (Tab, Enter/Space, arrows, Esc). The page reacts to the choice exactly as before. Account / group / template pickers: search and Select all act on the rows shown.
6. **listsSame pushes:** with thousands of contacts, connect/disconnect WhatsApp, start and stop a campaign, change a setting: Contacts and Recent chats keep their rows (no empty list, no flicker); import a file or sync WhatsApp contacts: the new rows appear without reopening the page.
7. **Lazy pages:** right after start, open Leads (Maps) and a running campaign's progress page: both open, nothing missing; a Maps search started from the Contacts one-line bar runs.
8. Arabic and English, 1366x768 and 1920x1080, light and dark: side bar status not cut, text readable, focus ring on Tab.
9. **Mac** (`mac-v1.0.28` build, real Mac): smart list (city = Riyadh) count matches and refreshes before a send; remove a contact and Restore it; export a campaign report (CSV lands in Downloads); install over mac 1.0.25 keeps contacts, lists, accounts and the licence.

## HANDOFF 1.0.27 (hotfix, branch hark/1.0.27-hotfix, PR #40) — root causes and real-PC check

Root cause 1 (freeze, confirmed by the CI freeze test): `YajesPlus/YajesForm.WhatsAppSync.cs`, `WhatsAppSyncLoadCache()` (v1.0.26: line 576, batch loop with `await Task.Yield()` at line 646; live sync at line 158). Opening Contacts with an empty list sends `whatsapp-sync.load-cache`; it put every cached WhatsApp contact (owner: thousands) into the hidden contacts grid on the window thread, 500 rows at a time with `await Task.Yield()` between batches. In WinForms that continuation runs straight away inside the same posted message, so the window never got back to its message loop until all rows were added. CI freeze test on 1.0.26 code (run 51602859723): window did not answer for 13.4 s on Contacts with 20,000 cached contacts, `IsHungAppWindow` true, "(untracked work)" (it ran after an await, outside the tracked bridge call). The same `Task.Yield` pattern was in the live "Sync WhatsApp contacts" path and the inbox poll.
Fix: the cache is read, parsed and filtered (LIDs dropped, names cleaned) on a background thread; rows go in as whole `DataGridViewRow`s with one `AddRange` per 500 (no per-cell events), with `await Task.Delay(1)` between batches so the window answers; same for the live sync and inbox poll. Also off the window thread: `contacts-store.state`, `contacts-view.rows`, the 30 s contacts poll, `maps-state` (1.5 s seen on the window thread in CI); contacts.db uses WAL. Async bridge replies are now timed too (`bridge:<cmd>:reply` in `logs\ui-stalls.log`).
Root cause 2 (wrong numbers): WhatsApp now gives many chats a linked id (`<digits>@lid`) instead of the phone number. 1.0.26 stored those digits as "+<lid>" phone numbers, put the real phone (or "[in]", "<group>-in") in the label and repeated names. 1.0.27: `YajesPlus/Contacts/WaJid.cs` classifies ids, keeps LIDs as `lid:<digits>`, resolves the phone through wa-bridge.js (BridgeVersion 4, lidToPhone), shows "Unknown number" when WhatsApp has none, and cleans `auto-numbers.json` once (backup kept). PhoneNormalizer rejects LID digits; campaigns never send to a LID.
Diagnostics kept in the app: `YajesPlus/UiWatchdog.cs` writes `logs\ui-stalls.log` (slow window-thread work >= 500 ms, "not responding" >= 2 s). CI: `tools/uishots/FreezeRun.cs` via `tools/uishots/ui-evidence.ps1` (fails at >= 3 s; outputs freeze.json / freeze.log in the ui-evidence artifact).

CI freeze test with the fix (run 51606170028, PR head `d0cdef0`): longest time the window did not answer 108 ms (was 13,407 ms), not hung, 20,000 contacts loaded; saved numbers show real numbers or "رقم غير معروف", no "[in]", no repeated names. So the test reproduces the 1.0.26 freeze and passes with the fix.

Real-PC check (owner's PC, the one that froze):
1. Install YajesPlus-1.0.27.msi over 1.0.26. Open Contacts while WhatsApp is still connecting: no "not responding"; contacts appear within a few seconds.
2. Switch quickly between Contacts, Recent chats, Map leads and Saved numbers: the window always answers.
3. Saved numbers / inbox: no "+1363..." style numbers, no "[in]" labels, names not repeated; unknown ones show "Unknown number".
4. If anything still hangs, send `%LOCALAPPDATA%\YajesPlus\logs\ui-stalls.log`.

## HANDOFF 1.0.25 (UX pass, branch hark/1.0.25-ux, draft PR #36)

Web UI only; no C# changes, no Google Maps engine code touched, no new packages shipped. Details: docs/UX-INVENTORY-1.0.25.md.

Done (checked headless, AR + EN, 1280x720 and 1920x1080, mocked bridge, `tools/webui-check/ux-check.py`, in CI):
- Side bar: Home, Campaigns, Contacts, WhatsApp accounts, Settings; Favorites (reorder by drag or Alt+Up/Down), Recently used; Advanced (folded): Auto-reply, More tools.
- Merged duplicates: Broadcast studio / Scheduled sends / Templates -> Campaigns tabs; Warm-up / Group warm-up -> WhatsApp accounts tabs; Safety center -> Settings tab; Auto reply / AI reply -> Auto-reply; Maps leads -> Contacts > Map leads (tile hidden from the grid only). Tools grid 26 -> 17; every route still opens.
- Home: one-line Account Health bar (WhatsApp | Accounts | Queue | Security | Sync, expandable), 5 s refresh while visible, campaign progress bars, 3-step first run.
- Composer: setup column | message column (editor, variables, preview with Hide/Show).
- 100dvh shell with inner scroll; icon stroke 1.5 at 20/24 px; variable chips wrap.

Needs a real PC: drag-reorder of favourites in WebView2; `open-tool` -> `navigate` for merged tools (mock mirrors OpenToolSwitch); Sync item on a slow PC; RTL look of the health bar and composer.
Not done: vendored Lucide icon subset (kept the inline set); modals/forms pass; bento grid; version not bumped (stays 1.0.23; 1.0.24 is on another branch). Unused functions ccAccountsCard / ccWarmCard / ccAllSettingsCard kept one release.

## HANDOFF 1.0.26 (branch hark/1.0.26, draft PR #38) — real-PC checklist

Pre-release until every line below passes on a real Windows PC with real WhatsApp accounts:
1. Install YajesPlus-1.0.26.msi over 1.0.25; the licence still activates; contacts, lists and history are all there.
2. Make a list, restart the app: the list is still there. Remove a contact, then Restore it from the Contacts footer.
3. Smart list (e.g. city = Riyadh): the count matches; add a matching contact and it joins the list.
4. Save a Maps search with "Keep it up to date" + a list; after the daily run the new leads are in contacts and the list, none twice. Maps results themselves look exactly like 1.0.25.
5. Put one number as 05… in a manual list and 9665… in a smart list, send a campaign to both: it gets one message.
6. Pick contacts from a 2000+ contact list: scrolling is smooth, search and Select all work.
7. Unplug the internet / close WhatsApp mid-action: the message says what to do (no technical text).
8. Arabic and English, 1280x720: every dialog fits, footer buttons visible; Tab shows a focus ring.
9. Old Windows Forms button preview with `<b>` in the text shows the text, not bold.

## Branches

| Branch | What it is |
|---|---|
| `release/1.0.0` | Last shipped release line (v1.0.10, `118b0ca`). Pushes here build automatically. Target of the 1.0.14 pull request. |
| `rel/1.0.10`, `rel/1.0.11` | Older integration branches (1.0.10). |
| `app-1.0.11`, `ux-1.0.12`, `ux-1.0.13` | 1.0.11 to 1.0.13 work, integrated in that order, never tagged. Do not start from `app-1.0.11`. |
| `rel-1.0.14` | 1.0.14 work (this round). |
| `ux3/audience`, `ux3/compose`, `ux3/wa` | Round 3 team branches (from `ux-1.0.13`), merged into `ux-1.0.19`. |
| `ux19/engine`, `ux19/contacts` | 1.0.19 parts B and C, merged into `ux-1.0.19`. |
| `ux-1.0.19` | 1.0.19 integration branch (round 3 + A + B + C). Not merged, not tagged. |
| `store/msix` (PR #5, Microsoft Store MSIX, signed free by Microsoft), `feat/*`, `dev/1.1.0`, PRs #5 to #8 | Owner's separate work. Leave them alone. |

## Build

Windows: see README "Building from source".

Linux or macOS (compile check only, no installer):

```
dotnet build YajesPlus.csproj -c Release -p:EnableWindowsTargeting=true
```

Expect 0 errors. Source files keep the line endings they already have (most C# files in `YajesPlus/` are CRLF, newer files LF); do not convert them, it makes diffs unreadable.

## Test

- **CI** (`.github/workflows/build-msi.yml`, "Build Yajes Plus"): runs on pull requests, on pushes to `release/**`, on `v*` tags, and on demand (Actions > Build Yajes Plus > Run workflow, or `POST /repos/samie3/YajesPlus-/actions/workflows/build-msi.yml/dispatches {"ref":"<branch>"}`).
  It builds, checks the Web UI scripts, builds the MSI, installs it on a clean Windows runner and runs 62 installer checks (first start, activation, upgrade from the previous release with the app open, Google Maps search, uninstall), then the activation gate check, the real-window screenshots and the send queue crash tests. Each installer check is printed twice in the job log (when it runs and again in the summary table), so counting "PASS" in the log gives 124; the "122 checks" noted for 1.0.10 was the same double count of 61 checks. Artifacts:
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
- Release notes: `docs/release-notes/` (1.0.14: English bullets start with `- ` and become the in-app update notes in `update.json`; the Arabic section uses `* ` so it shows on the release page only).
- 1.0.11 interface audit (which old windows are still reachable and what was done with them): `docs/release-notes/1.0.11.md` for users; the developer audit is summarised under "Open items" below.

## Sending and schedules (ux2/sending, 1.0.12)

- One source of truth for the WhatsApp window: `YajesPlus/WhatsAppSession.cs` (Find / FindFor / CanServe). A campaign reuses the connected window when it can send from the chosen accounts and only closes it (quietly, no "disconnected" toast) when it cannot. Pages read the live state with `YAJES.ui.whatsapp()` / `ui.whatsappConnected()` and the `yajes:connection` event.
- Schedules are started by the app itself (timer in `YajesForm.Schedules.cs`, every 15 s, same 3-minute window as before) while Yajes Plus is open or minimized. `ScheduleChecker.exe` (vendor helper with the old green window) is still installed for upgrade/uninstall compatibility but is never started; a copy left running by an older version is stopped and its `RUnONStartUpScheduleChecker` Run entry removed. Schedules do not run while the app is fully closed.
- Quick send: route `quick-send` (`WebUI/pages/quick-send.js`, strings in `i18n-sending2.js`, styles in `sending2.css`), the "Send" nav item and Home's "New message". It uses `campaign.start` with `firstMessageOnly`.

## Open items (1.0.11)

- Campaign run windows (RunSingle, RunGroup): moved into the main window on `ux/runner` (route `campaign-run`, results in `campaign-results`, C# side `YajesForm.CampaignRun.cs` + `CampaignRun.cs`; the run windows stay hidden and keep the sending logic). The quick filter dialog and the old Settings window were moved in by 1.0.14 (A3).
- Activation enforced by the main window itself and activation page time cut: done in 1.0.14 (A1, A2).
- Terms and goodbye pages on plus.yaajes.com: published and live (checked 20 Dec 2026), see "Web addresses".

## Status 20 Dec 2026, 21:40 +03 (read this first)

- Latest code: branch `rel-1.0.14`, PR #12 into `release/1.0.0` (3 green CI runs on 86ea4dc). Not tagged or published. Users are on v1.0.10.
- Owner test installer: branch `test-builds`, file `test/YajesPlus-1.0.14.msi` (sha256 7cc0c9e7...fb66). Delete the branch once a real release is out.
- **Bug found by the owner on a real PC (1.0.14, WebView2 159): every campaign recipient failed at once with "Not on WhatsApp" (0 sec, nothing sent).** Root cause found and fixed on `rel-1.0.14` (version now **1.0.15**, because the installer refuses a same-version reinstall over the owner's 1.0.14). See "WhatsApp number check and sending (1.0.15)" below.
- Do not publish until a real send works on the owner's PC (test installer `test/YajesPlus-1.0.15.msi` on branch `test-builds`).
- Owner decisions still open: OV code-signing certificate (SSL.com eSigner, ~$129/yr, needs his ID) or the free Microsoft Store route (PR #5); Velopack bridge release. (Moving user data from %ProgramData% to %LocalAppData%: decided YES on 23 Dec 2026, done in 1.0.22.)
- Other repos: site `samie3/yajes-plus-site` (plus.yaajes.com, live). Owner's second account `yaj3es-netizen` has Umal.ai, wazifati-ai, fursa-job-assistant.

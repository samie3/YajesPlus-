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

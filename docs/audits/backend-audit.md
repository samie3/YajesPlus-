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

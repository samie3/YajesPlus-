# Task queue (resume here)

Last checkpoint: 2026-12-09.

## Done
- Leads workspace (Google Maps) rebuilt as a WebView page with EN/AR strings, live progress, results paging and CSV export.
- `gosom/google-maps-scraper` 1.30.1 (MIT, hash-verified) integrated with its browser set bundled offline (`tools\gosom\fetch-gosom.ps1` builds the payload).
- SQLite results store with place-ID upsert (no duplicates), run history and per-job counters.
- Daily refresh through the per-user Windows task "YajesPlus Daily Maps" (`YajesPlus.exe --maps-daily`), configurable from the Leads page.
- Headless commands: `--maps-daily`, `--maps-stats`, `--maps-job-file`, `--maps-job-delete`, `--maps-schedule`.
- The two Maps tool cards open the in-frame Leads page; "Add to contacts" is deduplicated.
- Tests: `tests\ui-smoke\full-ui-regression.mjs` (32/32), `tests\ui-smoke\leads-ui-test.mjs` (13/13), `tests\ui-smoke\tools-open-test.ps1` (21/21), `tests\ui-smoke\web-routes-test.ps1` (9 routes EN/AR), `tests\ui-smoke\browser-smoke-test.ps1`.
- Install -> launch -> upgrade -> launch -> uninstall verified twice on a standard user account with the final MSI.
- `Microsoft.Bcl.AsyncInterfaces` and `System.Text.Encodings.Web` shipped versions now match their binding redirects; the stale `Unsafe` redirect was removed. Warning baseline is 171.
- Dead code and assets removed after reference checks: `LicenseModel.cs`, `Properties\Settings.cs`, `HelloWhats.Marketing\FrmSplash.cs`, `lib\MaterialSkin2Framework.dll`, `languages-archive`, unused HelpDocs css/js/font, orphaned `file-dialog.ps1`.
- Arabic `AppName` corrected to "ياجز بلس" and the untranslated Leads query placeholder localized.
- Interrupted-job recovery verified: a run killed mid-way restarts as Paused with a recovery message, Resume continues from saved progress (found 15, new 2, unchanged 13), and places survive restarts.
- Invalid input verified: empty search, out-of-range depth and invalid schedule time all return actionable errors (4/4 checks).
- Git repository initialized with `main` and `release/1.0.0` branches; checkpoints committed.

## Next (in order)
1. **WhatsApp live tests** (BLOCKED: needs the user to scan the QR code). Then exercise send, group join, member extraction, warm-up and scheduled sends end to end with a controlled recipient.
2. Rebuild the remaining legacy tool screens (all except Leads) as WebView pages with bridge commands and one functional test each. Suggested order: Google Contacts File, Website Contact Finder, Social Media Finder, Number Checker, Group Finder, ... each needs its backend workflow extracted from the WinForms handlers.
3. Extend the daily job model to the other data sources (social/contact finders) once their tools are rebuilt.
4. 125%/150% DPI verification and a clean Windows profile/machine install test.
5. Upgrade data-survival test (install 1.0.0, collect leads, upgrade to 1.0.1, verify `maps.db` intact, uninstall and verify it remains).
6. CS4014 unawaited `injectWapi` races (28 sites, worst in ChooseGroup, GrabChatList, GetGroupMember, GroupMemberAdder, GetPollResults) - needs a WhatsApp session to verify each fix.
7. Remaining legacy MessageBoxes and detached windows listed in the 2026-12-09 dialog audit.

## Rules
See `AGENTS.md` and `docs\START-HERE.md` (Rules not to break).

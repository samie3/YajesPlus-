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
- 1.0.1: direct paste import on Contacts and Google Contacts File (8/8); normalized `+`/`00`, dedupe and invalid-row counts.
- 1.0.1: Get Group Members rebuilt as a WebView page (group/community picker, extraction, dedupe, Excel). Live 12/12: 88 groups, 1,024 unique members saved.
- 1.0.1: embedded WhatsApp browser is parked on Back instead of closed (6/6); the dashboard stays connected and the same WebView is reused.
- 1.0.1: native ToolHost back glyph replaced with a drawn chevron; no more “|||”.
- 1.0.1: 44 review screenshots in `Release\screenshots-1.0.1` (all routes EN/AR, both new tool pages, 17 legacy tools, WhatsApp browser).
- 1.0.1: MSI/ZIP rebuilt; upgrade 1.0.0->1.0.1, uninstall and reinstall all exit 0; `maps.db`, profiles and WebView profile survive.

## Next (in order)
1. **WhatsApp write tests** (sending, group join, warm-up, scheduled sends) with a controlled recipient. Read-only group extraction is verified; the user can scan the QR if a session expires.
2. Rebuild the remaining **17 legacy tool screens** as WebView pages with bridge commands and one functional test each. Use `Release\screenshots-1.0.1\native-*.png` to prioritise. Suggested order: Check Group Links, Website Contact Finder, Social Media Finder, Number Checker, Group Finder, then the rest.
3. Add paste/import to any remaining data-entry tool where it helps (group links, scheduled sends).
4. Extend the daily job model to the other data sources (social/contact finders) once their tools are rebuilt.
5. 125%/150% DPI verification and a clean Windows profile/machine install test.
6. CS4014 unawaited `injectWapi` races (28 sites, worst in ChooseGroup, GrabChatList, GetGroupMember, GroupMemberAdder, GetPollResults) - needs a WhatsApp session to verify each fix.
7. Remaining legacy MessageBoxes and detached windows listed in the 2026-12-09 dialog audit.
8. Replace `app.ico` (legacy ear artwork) with the green Y mark if the user confirms that is the remaining logo change.

## Rules
See `AGENTS.md` and `docs\START-HERE.md` (Rules not to break).

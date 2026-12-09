# Yajes Plus UI smoke tests

These tests drive the actual running Windows application through UI Automation.

## `browser-smoke-test.ps1`

Starts the executable, opens Accounts, opens the embedded WhatsApp browser, and verifies:

- the main shell loaded;
- WhatsApp Web content is present;
- the browser is still inside the main window (`Back to tools` is available);
- no new `MainUC.Init_*.json` WebView2 error was written;
- no new crash log exists.

Run:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\browser-smoke-test.ps1 `
  -ExePath "D:\autos\bot\rebrand\Out\YajesPlus\YajesPlus.exe"
```

## `tools-open-test.ps1`

Requires the application to be running on the Tools page or home. It clicks all 21 tool cards, verifies each opens inside the main window with `Back to tools`, closes it, and reports a total. It does not exercise each tool's backend workflow.

## `web-routes-test.ps1`

Requires the application to be running. It clicks all nine primary routes in English and Arabic, captures screenshots at 1280x800, and captures Overview, Tools and Settings at 1366x768 and 1920x1040.

Run:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\web-routes-test.ps1
```

Screenshots are written to `C:\Users\2ww\AppData\Local\Temp\opencode\rebrand\final-shots` by default. Edit `$OutDir` at the top of the script to change the output directory.

## `leads-resilience-test.ps1`

Orchestrates an interrupted-job recovery test (needs Node.js >= 22). It starts the app, creates a uniquely named Leads search, starts it, kills the whole process tree mid-run, restarts the app, and verifies the job is marked Paused with a recovery message and can be resumed from saved progress. It also verifies the job and collected places survive a restart, and that invalid input (empty search, out-of-range depth, invalid schedule time) is rejected with actionable errors. It does not modify user data beyond creating its own test job.

Run:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File tests\ui-smoke\leads-resilience-test.ps1
```

## `full-ui-regression.mjs`

Node.js (>= 22) script that visits all nine routes in English and Arabic, exercises each screen's safe controls (audience tabs, sort headers, composer variants, tool categories and search, favorites, every settings tab), and fails on any uncaught page exception or console error. Like `leads-ui-test.mjs`, the application must be started with `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333`.

Run:

```powershell
node tests\ui-smoke\full-ui-regression.mjs 9333
```

## `leads-ui-test.mjs`

Node.js (>= 22) script that drives the Leads page through the WebView2 DevTools protocol. The application must be started with the environment variable `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS` set to `--remote-debugging-port=9333`. It creates a test search, runs it twice and verifies that the saved-place count only grows by genuinely unseen places, checks the results table, verifies the Maps tool cards open the Leads page in frame, transfers leads to contacts twice to confirm deduplication, toggles the daily schedule on, and checks Arabic/English rendering. The daily schedule task `YajesPlus Daily Maps` must be turned off afterwards, e.g. with `YajesPlus.exe --maps-schedule off`.

Run:

```powershell
node tests\ui-smoke\leads-ui-test.mjs 9333 ..\..\Release\screenshots
```

Arguments: port, optional screenshot folder.

## Notes

- The tests require an interactive desktop session. They cannot run in a service session.
- The WhatsApp browser test requires the WebView2 Evergreen Runtime.
- The tests do not send WhatsApp messages.
- The tests do not verify the internal functionality of the remaining legacy tools. Those still require their own functional tests with a logged-in WhatsApp session.
- The two Google Maps tool cards now open the in-frame Leads workspace instead of the legacy extractor windows.

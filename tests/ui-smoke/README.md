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

Requires the application to be running. It clicks all 21 tool cards and verifies each opens inside the main window. Native tools are closed with the in-frame ToolHost back button; the Google Maps cards and the Google Contacts File card open their in-frame WebView pages and are verified by page markers. It reports a total and does not exercise each tool's backend workflow.

## `contact-csv-test.mjs`

Node.js (>= 22) script that drives the redesigned Google Contacts File page through the WebView2 DevTools protocol. The application must be running with `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333`. It loads `fixtures/contacts-test.xlsx` through the bridge, verifies header detection, skipped blank rows, comma/quote escaping and numeric phone cells, generates names with prefix/step/suffix, searches, renames, exports a 31-column Google Contacts CSV, checks the exported bytes, switches to Arabic RTL and verifies the rows survive, and fails on any console error.

Run:

```powershell
node tests\ui-smoke\contact-csv-test.mjs 9333
```

Arguments: port, optional source xlsx, optional export path, optional screenshot folder.

## `browser-lifecycle.ps1`

Requires the application to be running with the DevTools port open. It opens the embedded WhatsApp browser, waits for the connected state, presses the native ToolHost back button, samples the dashboard connection for 12 seconds, and reopens WhatsApp. It passes only if the dashboard stays connected after leaving the page, the WebView target survives, and the same browser instance is reused on reopen.

Run:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File tests\ui-smoke\browser-lifecycle.ps1
```

Logs and screenshots are written to `%TEMP%\yajes-ui-tests`.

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
- The Google Contacts File card now opens the in-frame `contact-csv` workspace instead of the legacy WinForms generator.
- Latest local results (2026-12-09): `full-ui-regression.mjs` 32/32, `tools-open-test.ps1` 21/21, `contact-csv-test.mjs` 24/24, `browser-lifecycle.ps1` 6/6.

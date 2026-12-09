# HelpDocs / embedded browser fix notes

## Scope
- Tools (wrench) page: `WaSenderForm.LoadDocument()` loads `file:///<cwd>/HelpDocs/Dashboard.html` into the WinForms `webBrowser11` control. Not edited (owned by another agent).
- Embedded browser: `HelloWhats\Browser.cs` (WebView2). Edited.
- Build was not run.

## 1. HelpDocs asset check (bin\Release\net48\HelpDocs)

The output folder is identical to `C:\Program Files (x86)\Yajes\Yajes\HelpDocs` (same files, same sizes). Nothing was copied because nothing that exists in the installed folder is missing from the output.

Local references from `Dashboard.html` (CSS, JS, images): all resolve.

Missing referenced files (all also missing from the installed Yajes folder, so they cannot be copied from there):

| Referenced by | Missing target | Impact |
|---|---|---|
| css/mdb.min.css | `font/roboto/Roboto-Thin.*` (eot/woff/ttf/woff2), `Roboto-Bold.*` (eot/woff/ttf/woff2) | Only used if a page asks for weight 200 or 700. Browsers fetch @font-face files lazily, so the page should render fine with fallback fonts. |
| css/mdb.min.css | `font/roboto/*.eot`, `*.woff`, `*.ttf` for Light, Regular, Medium | Legacy fallbacks. Modern engines use the `.woff2` entries, which are present. |
| css/mdb.min.css | `img/svg/arrow_left.svg`, `img/svg/arrow_right.svg`, `img/overlays/01.png` to `09.png` | Used only by optional MDB components (carousel/overlays). Not referenced by `Dashboard.html`. |

Not treated as missing: `jquery.min.js` contains a false match (`j.src`), which is minified JavaScript, not a file path. External CDN links (fontawesome, popper) need internet access and are not local files.

## 2. Changes made

File: `D:\autos\bot\rebrand\YajesPlus\HelloWhats\Browser.cs`

- Constructor, after `webView.NavigationCompleted += NavigationComplete;` (line 134): added `webView.NavigationCompleted += NavigationResult;`.
- `webView_NavigationStarting` (lines 139-145): after `addressBar.Text = text;`, added `materialLabel1.Visible = false;` and `webView.Visible = true;`.
- New method `NavigationResult` (lines 147-152): on completion it shows the WebView2 control only when `e.IsSuccess`. On failure it hides the control and shows the label: "This page could not be opened. Check your internet connection and try again."
- `NavigationComplete` (lines 154-159): added an early `return` when `!e.IsSuccess`, so no scripts or WAPI injection run on an error page.
- `RunUserscripts` (line 210): added the same early `return` when `!e.IsSuccess`.

Effect: a failed or canceled navigation (including "Navigation to the webpage was canceled") shows the friendly label instead of the raw WebView2 error page.

Known limitation: if the user starts a new navigation while the previous one is still loading, the previous one may report a cancel. The view is restored by the next completion, so the final state is still correct.

## 3. Related finding (not edited, for the lead)

`WaSenderForm.LoadDocument` builds the tools page from `HelpDocs`. The output folder is only correct if `HelpDocs` is copied at build time. Confirm the `HelpDocs` folder is listed in `HelloWhats.csproj` with `CopyToOutputDirectory` set to `PreserveNewest` (or `Always`), or the wrench page will fail again on the next clean build.

## 4. Manual verification steps

1. Build the project in Visual Studio or with `dotnet build` (the build agent runs this, not this note).
2. Run the app from `bin\Release\net48\` (or the built output).
3. Open the wrench (tools) section. Confirm that `Dashboard.html` renders with the icon grid. If it still shows "Navigation to the webpage was canceled", check that `bin\Release\net48\HelpDocs\Dashboard.html` exists.
4. Open the embedded browser (WebView2). Confirm that google.com loads normally.
5. Test the failure path: disconnect the internet (or block the site with a hosts entry) and enter `https://example.invalid` in the address bar. Expected: no WebView2 error page; the label "This page could not be opened. Check your internet connection and try again." appears.
6. Reconnect, enter a valid URL. Expected: the label disappears and the page loads.
7. Use the back/forward/refresh buttons after a failure. Expected: the page returns without errors.

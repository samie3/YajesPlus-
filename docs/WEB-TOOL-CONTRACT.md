# Web tool page contract (1.0.1 redesign)

You are converting one legacy WinForms tool into a modern WebView page. The WebUI is a single
WebView2 page (`https://yajes.local/index.html`) served from `HelloWhats\WebUI`. The C# side is a
WinForms app (`HelloWhats` namespace, `WaSenderForm` partial class).

## Files you may create or edit

Only the files assigned to you:
- `HelloWhats\WaSenderForm.<Tool>.cs` (new C# partial, `<Tool>` = your tool name)
- `HelloWhats\WebUI\pages\<route>.js` (new page file)

Do **not** edit `app.js`, `i18n.js`, `styles.css`, `index.html`, `WaSenderForm.cs`,
`WaSenderForm.WebBridge.cs`, `WaSenderForm.ToolCommands.cs` or any other tool's files. Do not
build or run the project: another agent compiles everything at the end.

## C# side

Register your command prefix once with a static field initializer (the registry is lazy, order
does not matter):

```csharp
private static readonly bool toolGroupFinderRegistered = RegisterToolCommands("group-finder.", (form, type, payload) => form.ExecuteGroupFinderCommand(type, payload));
```

Command names must be `"<prefix><action>"`, for example `group-finder.list`,
`group-finder.start`, `group-finder.stop`, `group-finder.clear`, `group-finder.export`,
`group-finder.import`. Use only your assigned prefix.

Return `new WebCommandResult { Data = new { ... } }`. For long operations set
`Async = async delegate { ... return data; }` (the bridge handles the reply without blocking the UI).
Throw `InvalidOperationException` with a clear message for user errors. Never show a MessageBox,
never open a new window from a command.

### Driving the legacy backend

Read the legacy form first (path given in your task). Reuse its real logic instead of
reimplementing it: create one instance lazily (hidden, `TopLevel = false` is NOT needed if you
never show it), call its event handlers or public/internal methods, and read its results (grids,
status labels, lists). Keep the instance in a field; dispose it on clear. If the legacy form
requires `Show()` or a visible WebView to work, show it inside the existing ToolHost via
`OpenTool(form, title)` is NOT allowed from your command (it would replace the page) - instead
call the same helper methods the form uses directly (`WPPHelper`, `SqLiteBaseRepository`,
`ProjectCommon`, `Utils.GetActiveWebView(Utils.waSenderBrowser)`, ...). Prefer the direct service
calls over the form when the form only wraps them.

Respect the existing architecture: WhatsApp work goes through the shared embedded browser
(`Utils.waSenderBrowser`, `WPPHelper`), never a new browser window. Use `Strings.IsRTL()` for
Arabic decisions. Localize any dialog title or error with EN/AR text inline if there is no
`Strings` member.

## WebUI side

Create `WebUI\pages\<route>.js`. It runs after `i18n.js` and `app.js`. Available globals:

```js
window.YAJES.i18n.add("en", { "myTool.title": "..." });
window.YAJES.i18n.add("ar", { "myTool.title": "..." });   // Arabic must be complete and natural

window.YAJES.registerToolPage("my-route", {
  titleKey: "myTool.title",
  render: function () { return "<div class=\"page\">...</div>"; },
  bind: function () { /* optional: attach listeners after render */ },
  actions: {
    "my-tool-refresh": function (element) { /* data-action handler */ }
  }
});
```

Helpers in `window.YAJES.ui`: `t`, `esc`, `icon`, `header`, `emptyState`, `toast`, `num`,
`bridge`, `showModal`, `closeModal`, `render`, `navigate`, `logActivity`, `state()`. Style with the
existing classes from `styles.css` (`page`, `card`, `pad`, `button primary|secondary|ghost|danger`,
`toolbar`, `toolbar-left`, `toolbar-right`, `table-wrap`, `stat-grid`, `stat`, `stat-value`,
`field`, `field-grid`, `empty-inline`, `badge`, `mono`, `muted`, `subtle`, `text-xs`, `mt-12`).
For page-specific CSS inject a `<style>` once from your JS file (a module-level string appended to
`document.head` guarded by an id) - do not edit `styles.css`.

`bridge.send(type, payload, timeoutMs)` returns a promise. Always catch errors and show
`toast(error.message, "error")`. Use a progress poll (e.g. `setInterval` in `bind`, cleared on
completion) when the backend reports progress state.

## UX bar

- Match the modern pages already in the app (`contact-csv`, `group-members` in `app.js` are the
  reference style): page header with title/subtitle/actions, cards, clear status, empty states.
- Everything works in English and Arabic (RTL flips automatically via `document.dir`).
- No new windows, no MessageBox, no debug output.
- Handle: not connected to WhatsApp, empty input, engine missing, long operations with a busy
  state, and user cancellation.
- Keep it simple and functional: no features that do not exist in the legacy backend.

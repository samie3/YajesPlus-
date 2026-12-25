# Yajes Plus 1.0.28: speed + design audit

Branch `hark/1.0.28-audit`, audited tree `release/1.0.0` @ `8a1f0a1` (v1.0.27).
Everything below was measured in headless Chromium with the mocked bridge (`tools/webui-check/mock-bridge.js`, 2,000 contacts,
34 groups, 215 Maps places). It proves rendering, loading and layout; it does not measure WebView2 start-up or the C# side on a real PC
(the CI `ui-evidence` job keeps doing that).

Severity: **P1** = the user sees it on a main screen, or a clear speed win; **P2** = visible but narrow, or a moderate win;
**P3** = hygiene / consistency.
Owner column = the 1.0.28 stream that owns the file (`perf`, `design`, `engine`).

## How to re-run

```
pip install playwright==1.66.1 && python -m playwright install chromium
python tools/webui-check/perf.py out --runs=5 --routes --coverage           # speed: start-up, every route, state pushes, coverage
python tools/webui-check/perf.py out --runs=5 --cpu=4                         # the same on a 4x slower CPU (low-end office PC)
python tools/webui-check/perf.py out --runs=5 --budget=tools/webui-check/perf-budget.json   # the CI gate
python tools/webui-check/design-audit.py shots --lang=ar --vp=1366x768        # screenshots + contrast / clipping / targets / type
python tools/webui-check/design-audit.py shots --lang=ar,en --dark-only      # dark mode, five main sections
```

## Baseline numbers (v1.0.27, `8a1f0a1`)

### Cold start, 1366x768, median of 5 starts (2-core sandbox)

| Lang | First paint | Workspace drawn | Files | Bytes | JS | CSS | Fonts | Long tasks | DOM nodes |
|---|---|---|---|---|---|---|---|---|---|
| Arabic | 208 ms | 320 ms | 65 | 1,602 KB | 1,034 KB | 287 KB | 268 KB | 0 | 405 |
| English | 240 ms | 285 ms | 62 | 1,333 KB | 1,034 KB | 287 KB | 0 KB | 0 | 402 |
| Arabic, CPU 4x slower | 288-1,080 ms | 431-1,324 ms (median 1,029) | 65 | 1,602 KB | | | | 2 (185 ms, longest 103) | |
| English, CPU 4x slower | 272-364 ms | 434-512 ms (median 455) | 62 | 1,333 KB | | | | 1 (90 ms) | |

- **38 % of the start-up JS + CSS is used** by the time the first screen settles (466 KB of 1,236 KB, Chrome coverage).
- 25 stylesheets (21 linked by `index.html`) and 37 scripts, of which 23 are i18n files (263 KB, both languages).
- Arabic start downloads all three Cairo weights as TTF (268 KB); English downloads none until an Arabic string appears.

### Opening a page (after start, Arabic, time to the first painted frame)

| Page | Drawn | Script loaded on first visit | Long tasks | DOM |
|---|---|---|---|---|
| leads (Maps customers) | 112-140 ms | 158 KB (Leaflet JS+CSS) | 51-66 ms | 1,689 |
| quick-send | 107-136 ms | 64 KB | 0 | 518 |
| campaigns | 62-90 ms | 37 KB (logo.png only) | 0 | 607 |
| contacts | 48-71 ms | 0 | 0 | 1,531 |
| every other tool page | 13-45 ms | 16-91 KB (its `pages/*.js`) | 0 | 296-598 |

### A full state push (C# `PushWebState` -> `applyState` -> re-render), 10 pushes per page

| Page | State JSON | Apply + render (median / max), Arabic | English |
|---|---|---|---|
| campaigns | 139 KB | 25.2 / 42.0 ms | 7.8 / 16.9 ms |
| contacts | 139 KB | 11.1 / 26.3 ms | 5.2 / 5.6 ms |
| settings | 139 KB | 11.0 / 17.9 ms | 2.9 / 4.3 ms |
| home | 139 KB | 7.8 / 12.5 ms | 4.9 / 8.1 ms |

139 KB is for 2,000 contacts; the push carries **every contact on every push** (see F1), so it grows linearly with the list
(~70 bytes per contact: 20,000 contacts = ~1.4 MB serialised on the window thread and parsed in the page, 25 call sites).

### After 1.0.28 (integration branch `hark/1.0.28`, same sandbox, same session as a re-run of the baseline)

| Cold start, median of 5 | Baseline re-run (`8a1f0a1`) | 1.0.28 |
|---|---|---|
| Arabic: files / bytes / JS / CSS | 65 / 1,602 KB / 1,034 KB / 287 KB | 62 / 1,432 KB / 855 KB / 297 KB |
| English: files / bytes / JS | 62 / 1,333 KB / 1,034 KB | 59 / 1,164 KB / 855 KB |
| Arabic: first paint / workspace drawn | 248 / 254 ms | 220 / 235 ms |
| Arabic, CPU 4x slower: drawn / long tasks | 583 ms / 2 (173 ms) | 604 ms / 2 (163 ms) |
| English, CPU 4x slower: drawn | 506 ms | 464 ms |

- Start-up JS is 179 KB (17 %) smaller: `pages/leads.js`, `leads-import.js` and `pages/campaign-run.js` load on first use
  or when the window is idle (`tools/webui-check/lazy-check.py`). Start-up *time* is within the sandbox's noise (the
  first baseline measured 320 ms drawn; a re-run in this session 254 ms), so the gain is bytes and work per update, not
  a faster first frame.
- State push replay (10 pushes, the synchronous part): 0.7-1.3 ms median per push on every page (baseline 7.8-25 ms):
  the redraw now happens once per frame. The C# side sends `listsSame: true` instead of unchanged contacts / groups /
  recent chats, so most pushes no longer carry the 139 KB lists (perf.py replays full pushes, so its JSON size column
  still shows 139 KB).
- Pages: first open of Leads 97-128 ms (loads its script + Leaflet, 158 KB), Quick send 103 ms (261 KB), every other
  page 4-44 ms.
- Windows CI runner (PR #48): AR first paint 84-88 ms, drawn 84-102 ms, 1,451 KB (CRLF checkout), EN drawn 80-99 ms; Leads first open 79-80 ms; freeze test with 20,000 contacts: longest window stall 127 ms.
- CI budget `tools/webui-check/perf-budget.json`: sizes, files and DOM nodes about 15 % above the CI numbers; time limits about 3x the CI medians (a 15 % time limit fails at random on a shared runner).

### Design pass: 142 views (32 pages + activation, AR + EN, 1366x768 + 1920x1080, + 10 dark-mode views)

| Check | Result |
|---|---|
| Page errors / console errors | 0 |
| Raw i18n keys on screen | 0 |
| Mojibake | 0 |
| Horizontal overflow (window, content, top bar) | 0 |
| Text below WCAG AA contrast | 519 element-views, ~35 distinct rules (F4, F5) |
| Text cut by its own box | 579 element-views, nearly all the 3 px vertical cut of the side bar labels (F12) |
| Text truncated with an ellipsis | 83 (69 = "WhatsApp connected" in the English side bar, F7) |
| Targets smaller than 24x24 px | 156 element-views, ~15 distinct controls (F10) |
| Distinct font-size / weight pairs on screen | 52 (25 distinct `font-size` values in the CSS, 14 of them half-pixels) (F13) |
| Distinct button looks (height / size / weight / radius / padding) | 22 (F14) |

Screenshots: `docs/screenshots/` (see its README), every page AR + EN at 1366x768 and 1920x1080, plus dark mode.

## Findings, ranked

| # | Sev | Area | Finding | Where (file:line) | Owner | Status |
|---|---|---|---|---|---|---|
| F1 | **P1** | perf | Every state push serialises the **whole contact grid** (`ReadContactsForWeb` walks every `gridTargets` row) plus all groups and recent chats, on the window thread; 25 places call `PushWebState`. 139 KB for 2,000 contacts, ~1.4 MB for 20,000, then parsed and re-rendered by the page. The page only needs counts + the first screenful (the Contacts page already pages its table). | `YajesPlus/YajesForm.WebBridge.cs:74` (`PushWebState`), `:411` (`BuildWebState`), `:443` (`contacts = ReadContactsForWeb()`), `:1311` | perf (C# bridge) | Fixed (perf: state pushes send `listsSame` instead of unchanged lists) |
| F2 | **P1** | perf | `applyState` re-runs `applyStaticText()` (every `data-i18n` node), `renderChrome()` and a full `render()` (page `innerHTML`) on **every** push, even when nothing the page shows changed. 25 ms median / 42 ms max on Campaigns in Arabic; on a 4x slower CPU this is a visible hitch per push. Diff the incoming state (counts, connection, running, messages) and re-render only what changed. | `YajesPlus/WebUI/app.js:459-512` (`applyState`), `:503-511` | perf | Fixed (perf: one redraw per frame; side/top bar written only on change) |
| F3 | **P1** | perf | 62% of start-up JS+CSS is unused at first paint. Largest eager files that are not needed for Home: `pages/leads.js` 138 KB (27 % used), `pages/campaign-run.js` 47 KB (9 %), `contacts-plus.js` 46 KB (18 %, already async), `ux19.js` 18 KB (11 %), and 23 i18n files carrying **both** languages (263 KB; only one is shown). leads/campaign-run are eager only to receive background progress; a 1 KB listener stub could buffer those events and load the page on first visit. | `YajesPlus/WebUI/index.html:130-151` (i18n), `:163` (leads.js), `:165` (campaign-run.js), `app.js:842-846` (comment explaining why) | perf | Fixed in part (perf: leads.js, leads-import.js, campaign-run.js load on first use / when idle; i18n still both languages) |
| F4 | **P1** | design / a11y | **Dark mode:** active segmented buttons, the active language button and the active section tab are white text on mint `#5ee6a8` = **1.57:1** (needs 4.5). Seen on every dark page (top-bar `ع` / `EN`, Settings language/theme, audience tabs, launch panel). `ux21.css` hard-codes `#fff` on `var(--brand)`, which is mint in dark mode. Use an on-brand token (dark ink in dark mode). | `YajesPlus/WebUI/ux21.css:105`, `:106`, `:112`, `:134`, `:326`; dark brand `styles.css:105` | design | Fixed (design, 1.0.28) |
| F5 | **P1** | design / a11y | The "subtle" grey `#767682` is **4.48:1** on white (fails AA by a hair) and **3.47:1** on the active nav pill / active tab (`#e2e1ef`), used for side-bar counts, the Advanced label, tab counts, stat footers, table hints, pager text, all `.text-xs.subtle` helper lines (10-11 px, so they need 4.5). Darken `--subtle` to ~`#6b6b78` (4.9:1 on white) and use `--muted` inside active pills. | `YajesPlus/WebUI/ux21.css:38` (`--subtle`), `styles.css:373` (`.nav-badge.subtle`), `styles.css:350` | design | Fixed (design, 1.0.28) |
| F6 | **P1** | design | Settings > Workspace shows "You are on the latest version" next to a button labelled **"Update now"** that only checks for updates. Misleading: label it "Check for updates" / "التحقق من التحديثات" unless an update is available (then "Install"). | `YajesPlus/WebUI/app.js:3787-3789`, `i18n-ux21.js:58`, `:169` | design | Fixed (design, 1.0.28) |
| F7 | P2 | design | English side bar truncates the connection pill to **"WhatsApp con…"** at every width (the side bar is a fixed 246 px). The most important status in the app is cut. Shorter string ("Connected") or let it wrap to two lines. | `styles.css:392`, `ux21.css:83`, `styles.css:43` (`--sidebar-width`) | design | Fixed (design, 1.0.28) |
| F8 | P2 | design | Section tabs (top bar: Campaigns, Settings, Contacts) draw the icon touching its label ("⚙General", "⚡رسالة سريعة") at 1366 and 1920 in both languages. | `ux21.css:103` / `:341` (`gap` on `.x21-tabs .panel-tab`), `ux25.css:14` (20 px icons in 26 px tabs) | design | Fixed (design, 1.0.28) |
| F9 | P2 | design | Home leaves **half the screen empty** at 1366x768 and two thirds at 1920x1080 (content ends at y=476); the two cards rows are fixed-height and there is no recent activity / tips block. Same on Tools and Settings at 1920 (cards capped, large blank canvas). | `ux20-overview.css` (home grid), `app.js` home render | design | Open |
| F10 | P2 | design / a11y | Small targets (< 24 px): `.text-link` buttons are 18 px tall everywhere (card footers "Profile, photo and colour", "Google settings", "Manage", "View all"); the activation key boxes are **21 px wide** (16 boxes); auto-reply on/off switches are 20 px tall; `.cmp-link` 21 px. | `styles.css:478` (`.text-link`), `activate.css:303` (`.act-key-input`), `pages/auto-reply.js` `.ar-switch`, `composer.css` `.cmp-link` | design | Fixed (design, 1.0.28) |
| F11 | P2 | design | Maps search card reserves an empty line (`p.m20-parse`, `min-height: 1.2em`) between the search box and "City (optional)", so the card has a visible hole when there is no hint. Collapse it when empty. | `maps.css:149`, `pages/leads.js:1504` | design | Fixed (design, 1.0.28) |
| F12 | P3 | design | Side-bar labels, the connection title and profile name are `overflow: hidden` with line-height 16.9 px while Cairo needs 20 px: the box cuts 3 px of the glyph box (risk of clipping Arabic marks such as hamza / shadda on some words). Use `line-height: 1.5` or `overflow-y: visible` (`text-overflow` only needs `overflow-x`). | `styles.css:361`, `styles.css:392`, `styles.css:410`, `shell.css:46` | design | Fixed (design, 1.0.28) |
| F13 | P3 | design | Type scale drift: 25 different `font-size` values in the CSS (14 half-pixels: 9, 9.5, 10.5, 11.5, 12.5, 13.5, 14.5 px ...), 52 size/weight pairs on screen; 10 px Arabic text in the side bar badges and phone preview. Proposed scale: 11 / 12 / 13 / 15 / 18 / 22 / 26, weights 400 / 600 / 700. | `compose3.css:79`, `:97`, `:100`, `styles.css:432`, `:650`, `:653`, `:673`, `composer.css:42`; all CSS files | design | Fixed (design, 1.0.28) |
| F14 | P3 | design | 22 distinct button looks; the main ones: 32 px/13 px/r8 (73), 26 px/12 px/r6 (64), 28 px/12 px/r8 (37), 28 px/12 px/r6 (32), pills r999 at 26 / 29 / 30 px. Tokens are defined three times (`styles.css:30-110`, `ux20.css` `--ux20-*`, `ux21.css:30-60`). | `styles.css`, `ux20.css`, `ux21.css` | design | Open |
| F15 | P3 | perf | Arabic start loads 3 Cairo TTF weights (268 KB). WOFF2 subsets (Arabic + Latin) would be ~110 KB; 600 could be synthesised from 700 or dropped. | `styles.css:1-20` (`@font-face`), `fonts/` | perf | Open |
| F16 | P3 | perf | 25 stylesheets / 37 scripts are separate requests from local disk; each blocks parsing. A build-time concatenation (same order) would cut ~60 requests to ~4 with no behaviour change. | `index.html:9-29`, `:130-167` | perf | Open |
| F17 | P3 | design | Icon-only toolbar buttons with no visible label on Campaigns (speed gauge, document, help) and Contacts (export, copy, Google, delete): they have `aria-label` / `title`, but non-technical users cannot tell them apart. | Campaigns / Contacts toolbars (`app.js`) | design | Fixed (design, 1.0.28) |
| F18 | P3 | design | Maps "All categories" select is cut to "كل التصنيف" at 1366 (fixed width select). | `pages/leads.js` filter row, `maps.css` | design | Fixed (design, 1.0.28) |

**Counts:** P1 6, P2 5, P3 7. After 1.0.28 integration (PR hark/1.0.28): 13 fixed, F3 in part, F9 / F14 / F15 / F16 open (product or larger build decisions). No errors, raw keys, mojibake or horizontal overflow on any of the 142 views.

## What the checks do not cover

- WebView2 cold start (process + runtime) and C# work before the page: measured by CI `ui-evidence` (`tools/uishots`), not here.
- Real data sizes: the mock has 2,000 contacts; F1 scales with the real list.
- Long tasks are counted from Chromium's Long Tasks API (> 50 ms); the 2-core sandbox and CI runners are noisy, so the CI budget
  (`tools/webui-check/perf-budget.json`) is deliberately generous; the integrator tightens it after the perf fixes land.

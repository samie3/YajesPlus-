# UI 2.0: compact, one design system, no duplicates

Branch `hark/ui-v2` (from `release/1.0.0` at v1.0.32). **Frontend only**: `YajesPlus/WebUI`, `tools/webui-check`, `docs`. No C# / backend change, the bridge calls are the same.

Images: `before/` = fresh v1.0.32 renders (mocked bridge, 1366x768). `after/` = this branch, same mock. `real/` = the owner's own PC running v1.0.32 with real data (63,253 contacts, 274 groups, 448 Maps leads); these showed the problems the mock did not.

| Before (v1.0.32) | After (UI 2.0) |
|---|---|
| ![](before/en-1366x768-light-home.png) | ![](after/en-1366x768-light-home.png) |
| ![](before/ar-1366x768-light-quick-send.png) | ![](after/ar-1366x768-light-send.png) |
| ![](before/en-1366x768-light-settings.png) | ![](after/en-1366x768-light-settings.png) |
| ![](before/en-1366x768-light-contacts.png) | ![](after/en-1366x768-light-contacts.png) |

## Every change

### Design system (audit F14)
- One token set (colours, radius, spacing, type) defined once in `styles.css` + `ui2.css`; the duplicate `--ux20-*` / `ux21` token blocks now point at it.
- Three button variants only (primary, secondary, ghost) in two sizes; old one-off button looks map onto them.
- Dark mode: every text passes WCAG AA (checked on all 88 views); status chips got dark-mode colours.

### Shell
- One top bar: search, language, light / dark toggle, update badge and **one** WhatsApp status pill (the only status source; the sidebar status card is gone).
- Page tabs and page actions sit in one 44 px bar.
- **Sidebar ⇕ arrows fixed**: each sidebar row turned into a tiny scroll box on Windows and drew up / down arrows next to every item (real screenshot `real/sidebar-arrows-ar.png`). Rows no longer scroll.
- "Recently used" list hidden (it repeated the main nav and More tools).
- Toasts top centre, so they no longer cover the primary button.
- Cairo font as WOFF2 subsets (audit F15).

### Home (audit F9)
- One screen with no scroll at 1366x768: next-step strip, four stat tiles, campaigns and WhatsApp numbers side by side; the window is filled at 1920 too.
- All-zero stat rows are hidden (here and on tool pages such as Website Contact Finder).

### Send
- Quick message + New campaign merged into **one Send tab** in three columns (To, Message, Preview & send) with one "+ Insert" menu for name / variables / media. No page scroll at 1366x768.
- Broadcast Studio safety card: today / remaining / delay were shown twice (tiles and a bar with its own captions); only the tiles and a thin bar stay.

### Settings
- **Tabs no longer overflow** (real screenshot `real/settings-tabs-overflow-en.png`): Overview tab removed (it repeated Home), language and theme removed from Settings (they live in the top bar).
- Advanced: the activity log showed every row (dozens, long page scroll: `real/settings-activity-long-dark-en.png`); it now shows the latest 8 with "Show all (N)". The empty "Broadcast campaigns" card is hidden until there is a campaign.

### Contacts
- **One toolbar** instead of stacked toolbars (real screenshot `real/contacts-stacked-toolbars-ar.png`): search, account, status, sort, More, Save view, Smart list in one row.

### Other pages
- Templates: bigger cards. Auto-reply: the duplicate Smart reply tab removed (one Rules & AI view).
- Social Media Finder: the platform checkboxes were stretched into big grey squares and "X / Twitter" wrapped (`real/social-finder-checkbox-ar.png`, `real/social-finder-dark-en.png`); fixed size now, labels on one line, the country-code and email-domain lists are tall enough not to scroll.
- Poll results: an error showed twice (warning line + toast); now once.

### Owner direction, 27 Dec 2026 (non-technical users; fewer words, connected steps)
- **Copy diet everywhere**: a helper line longer than a few words under a setting, card title or empty state is no longer printed; it moves into the (i) tip next to its title (`trimHelperText` in `app.js`, runs after every render). Stand-alone footnotes (rules-file path, "stored in the app database", etc.) are hidden. Warnings / notices are never touched.
- **Shorter texts, EN + AR**: Home ready line ("{count} recipients ready."), schedules in-app / tray lines, Poll results connect line, Safety status and "same switch" note, Website Contact Finder hints, warm-up "Open Closed accounts first", Google "not verified" note, "Resend to not sent" and its result lines.
- **Next step beside the current one**: a toast can carry one action button. After a contacts import the toast has **Send**, which opens Send with the imported list already picked. Already in place before this round: Maps leads "Send to selected" / "Campaign with these results", Contacts "Send to selected", finished campaign "Resend to not sent", Home next-step strip.

### 1.0.33 (owner's last asks, released as v1.0.33)
- **First run in one strip on Home** (`after/ar-1366x768-light-home-first-run.png`): Activate → Link WhatsApp → Add contacts → First send, read from the real state (the current step has the only primary button; Activate shows as passed with a clock while the free trial runs). It disappears when every step is done. The old welcome dialog and the automatic Home tour are retired (the Guide button stays).
- **QR link goes straight on**: when a number turns connected on WhatsApp accounts, a "WhatsApp linked" toast and, during the first run, Home with the next step.
- **Copy pass, AR + EN**: pace cards ("New numbers / Most campaigns / Warm lists · higher risk", one compact timing line), Send options ("Past chats only", skip-sent text in an (i) tip, "Offline numbers are skipped"), templates "Variables (i)" instead of a line of codes, Settings ("Run in tray", "Schedule alerts", Google feature lines), update dialog; dialogs with a form show a long description as an (i) tip beside the title; the empty campaigns card says one line.
- **Layout at 1920x1080**: Send columns share the width (1 : 1.5 : 1), the template picker uses the whole row (delete shows only for your own template), Home panels are as tall as their content, Settings › General in two balanced columns.

## Checks (all on this branch)
| Check | Result |
|---|---|
| `ux2-check.py --strict` ar/en x light/dark x 1366x768/1920x1080 (88 views) | 0 contrast, 0 overflow, 0 errors, 0 raw keys, 0 mini scroll boxes; Home / Send / Campaigns no scroll at 1366x768 |
| `ux-check.py` en 1280x720, ar 1920x1080 | 0 problems (28 views each) |
| `flows.py` | 72 checks, 0 failed |
| `lazy-check.py` | 56 checks, 0 failed |
| `perf.py` with `perf-budget.json` | 0 problems |
| `store-check.py` | 8 screens x 2 languages passed |

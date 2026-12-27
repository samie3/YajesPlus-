# UX inventory and simplification, 1.0.25

Owner's complaint: "not user friendly for non-tech, so many things, repeated or not merged things, not compact."
This file lists what the Web UI had at 1.0.23 (branch `hark/1.0.23-p0`, 5b5f4c5), where the same job showed up in more
than one place, and what 1.0.25 merges, renames or folds under **Advanced**. Nothing that works was deleted: every
route still opens (old links, Ctrl K, the app's `navigate` messages), and the bridge command coverage test is unchanged.

## 1. What existed (1.0.23)

### Side bar (6 items)
| Item | Route | Sub-tabs in the top bar |
|---|---|---|
| Overview | `home` | none |
| Send & campaigns | `quick-send` | Quick send, Scheduled campaign (`campaigns`) |
| Audience & leads | `contacts` | Contacts, Recent chats, Groups, Map leads (`leads`) |
| Automation & replies | `auto-reply` | Reply rules, Smart reply (`ai-reply`) |
| Tools (badge 26) | `tools` | none; 26 tiles, filter chips Collect / Groups / Leads / Automate / Safety / Favorites, Recent strip |
| Accounts & settings | `settings` | Control center, General, Sending, Connections, Maps, Advanced, About, Accounts (`accounts`) |

The side bar footer had the WhatsApp connection card and the profile button. The favourites list in the side bar
existed in code (`#nav-favorites`) but the element had been removed from `index.html` in 1.0.21, so starring a tool
never showed in the side bar.

### The 26 tools (Tools grid)
Group members, Active members, Save my contacts, Chat export, Poll results, Group joiner, Group links on the web,
Group finder, Create groups, Add members, Check group links, Auto reply bot, Number checker, Account warm-up,
Group warm-up, Scheduled sends, Google Maps leads, Website contact finder, Social media finder, Google contacts file,
AI reply, Broadcast studio, Saved numbers, Google contacts sync, Message templates, Safety center.

### Home (Overview)
Header with a "Quick send" button; next-step card with a 5-step checklist (Connect, Import, Template, Test, First
campaign); Recent campaigns; side column: Account health card (4 rows), Audience (contacts, groups), Quick actions
(New message, Import contacts, Find customers, All tools).

## 2. Duplicates and overlaps found

| # | The same job in two (or more) places | Where |
|---|---|---|
| D1 | Campaign list / reports | Broadcast studio tile (Tools) **and** Recent campaigns "View all" (Home) **and** Results button on the composer |
| D2 | Scheduled sends | Scheduled sends tile (Tools) **and** "Later" in the campaign composer, with no link between them |
| D3 | Templates | Message templates tile (Tools) **and** the template picker / Save as template in the composer **and** a Home checklist step |
| D4 | Auto reply | Auto reply bot + AI reply tiles (Tools) **and** the Automation section's two tabs |
| D5 | Warm-up | Account warm-up + Group warm-up tiles (Tools) **and** the Warm-up card in Control center **and** a tile on the Accounts page |
| D6 | Safety | Safety center tile (Tools) **and** Safety & pace card (Control center) **and** a Safety Center tile on the Accounts page **and** the Sending tab |
| D7 | WhatsApp accounts | Accounts tab under Settings **and** WhatsApp accounts card in Control center **and** "Add WhatsApp" header button in Control center |
| D8 | Settings sections | The tab row **and** an "All settings" card in Control center listing the same tabs |
| D9 | Maps leads | Google Maps leads tile (Tools) **and** the Map leads tab in Audience **and** "Find customers" on Home |
| D10 | Quick send | "Quick send" header button on Home **and** "New message" in Home's Quick actions |
| D11 | Version | "v1.0.x" chip in Control center **and** the Workspace card |
| D12 | Recent tools | Recent strip on the Tools page (now the side bar's Recently used) |
| D13 | Accounts page shortcuts | Account warm-up / Safety Center / Overview tiles under the account list, each already a tab or a section |

## 3. What 1.0.25 does

### Side bar: five plain sections, then favourites, recent, and Advanced (folded)
| Before | After (EN) | After (AR) | Route |
|---|---|---|---|
| Overview | Home | الرئيسية | `home` |
| Send & campaigns | Campaigns | الحملات | `campaigns` |
| Audience & leads | Contacts | جهات الاتصال | `contacts` |
| (Settings › Accounts tab) | WhatsApp accounts | حسابات واتساب | `accounts` |
| Accounts & settings | Settings | الإعدادات | `settings` |
| (none shown) | Favorites (starred tools, drag or Alt+Up/Down to reorder, unstar on hover) | المفضلة | |
| (Tools page strip) | Recently used (last 3 tools, not already a favourite) | آخر ما استخدمته | |
| Automation & replies | Advanced › Auto-reply | متقدم › الرد التلقائي | `auto-reply` |
| Tools | Advanced › More tools (badge 17) | متقدم › أدوات إضافية | `tools` |

Advanced is folded by default, remembers open/closed (`prefs.navAdvancedOpen`) and opens by itself when you are on one
of its pages. Each section has a tooltip that says what it is, what clicking does and what it needs.
Favourites and their order are saved in `yajes.favorites.v1` (localStorage of the app's WebView2 profile, which lives in
the Windows user's AppData, so it is per Windows user).

### Merges (each feature now has one home)
| Merged | Into | How it opens |
|---|---|---|
| D1 Broadcast studio | Campaigns › **All campaigns** tab | `broadcast` |
| D2 Scheduled sends | Campaigns › **Scheduled** tab | `schedules` |
| D3 Message templates | Campaigns › **Templates** tab; Home checklist step removed | `templates` |
| Quick send | Campaigns › **Quick message** tab (second; New campaign is first) | `quick-send` |
| D4 Auto reply bot, AI reply | Advanced › Auto-reply (its two tabs) | `auto-reply`, `ai-reply` |
| D5 Account warm-up, Group warm-up | WhatsApp accounts › **Warm-up**, **Group warm-up** tabs; Warm-up card removed from Control center | `warm-up`, `group-warm-up` |
| D6 Safety center | Settings › **Safety center** tab; tile removed from Accounts page | `safety` |
| D7 Accounts | WhatsApp accounts section; accounts card and "Add WhatsApp" button removed from Settings overview | `accounts` |
| D8 All settings card | removed (the tab row is the list) | |
| D9 Google Maps leads | Contacts › Map leads tab | `leads` |
| D10 Home "Quick send" header button | removed (Quick actions › New message) | |
| D11 Version chip | shows only when an update is waiting | |
| D12 Tools recent strip | side bar Recently used | |
| D13 Accounts page shortcut tiles | removed (tabs and sections) | |

The nine merged tools leave the More tools grid (26 → 17 tiles) but are not gone: a "Now inside a section" row under
the grid lists each with the section it opens in, a search on the Tools page still finds them, and Ctrl K still finds
them. "Control center" is renamed **Overview** (نظرة عامة) inside Settings and now holds Safety & pace, Workspace and
Google.

### Compact layout
- Shell is viewport-sized: `100dvh`, the window never scrolls, the content area scrolls inside (checked: no window
  scroll at 1280×720 and 1920×1080).
- Home: one-line **Account Health** bar (WhatsApp | Accounts | Queue | Security | Sync), every item opens its page, the
  chevron expands the detailed rows (remembered). Sync shows when the window last got fresh state from the app (health
  re-read every 5 s while Home is visible; "Late" after 30 s, "Failed" when the read failed). Recent campaigns show a
  progress bar and refresh every 5 s while a campaign is sending. First-run checklist cut from 5 to 3 steps
  (Connect WhatsApp, Import contacts, First campaign).
- Campaign composer: two columns. Left (start side): audience, senders, schedule, more options, Start / Test. Right:
  editor, variables, attachments, then the live preview, with a **Hide preview / Show preview** toggle (remembered).
  From 1600 px wide the preview sits beside the editor. The Insert variables row wraps instead of scrolling sideways.
- Icons: the app's own inline line-icon set, stroke normalised to 1.5 px; 20 px in the bars and tabs, 24 px for tiles
  and the next-step mark.

### Hidden under Advanced
Auto-reply (rules + smart reply) and More tools (group, collection and lead tools used less often). Nothing else moved
out of sight.

## 4. Checks
`python tools/webui-check/ux-check.py <out> [--chrome]` (mocked bridge) loads 28 routes in Arabic and English at
1280×720 and 1920×1080 and fails on page/console errors, raw i18n keys (any key of the app's own dictionaries, on screen
or in a tooltip/label), mojibake, horizontal overflow (page, content, top bar, tabs, any element), a window that
scrolls, a side bar that is not the five sections, wrong `dir`, a section tab that does not open its route, Advanced not
opening, favourites not showing or not reordering, and each merged tool not opening in its section. It runs in CI
("Build Yajes Plus", step "Web UI check").

## 5. Left for later / needs a real PC
- Replacing the inline icon set with a vendored Lucide subset (not vendored in this repo; not added).
- Drag-reordering favourites inside real WebView2 (checked here with Alt+Down; HTML5 drag in headless Chromium only).
- The real app's `navigate` after `open-tool` for merged tools (mock mirrors `YajesForm.OpenToolSwitch`).
- `ccAccountsCard`, `ccWarmCard`, `ccAllSettingsCard` in app.js are no longer rendered; kept for one release in case (removed by 1.0.33's dead-code pass; no longer in app.js)
  the owner wants a card back, then delete.

# Tools page notes

Owner: the Tools page, `HelpDocs\Dashboard.html`. Only this file was changed. No `.cs` file was edited, `css\` and `js\` are untouched, and `dotnet build` was not run.

Backup of the original page (outside the project, for rollback): `C:\Users\2ww\AppData\Local\Temp\opencode\tools-page\Dashboard.original.html`

## 1. Ids and data-ids kept

`WaSenderForm.cs` uses this page in three places:

- `setEnableDesableTools()` calls `setEnableDesable` with the `Box_*` wrapper ids.
- `setLanguages()` calls `changeLabel` with the `txt*` title ids and the `txt_*` heading ids, and `changeLabelByClass` with the classes `grabnow` and `startnow`.
- `Body_MouseDown11` (MouseUp on the body) calls `GetElementFromPoint` and reads `data-id`.

All of them are kept.

| Section | Wrapper id (`Box_`) | Title id | data-id | App label class (hidden) |
|---|---|---|---|---|
| Data extractors | `Box_GetGroupMembers` | `txtGetGroupMembers` | `GrabGroupMembers` | `grabnow` |
| Data extractors | `Box_ContactListGrabber` | `txtContactListGrabber` | `ContactListGrabber` | `grabnow` |
| Data extractors | `Box_GrabActiveGroupMembers` | `txtGrabActiveGroupMembers` | `GrabActiveGroupMembers` | `grabnow` |
| Data extractors | `Box_GrabChatList` | `txtGrabChatList` | `GrabChatList` | `grabnow` |
| Data extractors | `Box_PollReport` | `txtPollReport` | `PollReport` | `startnow` |
| Group tools | `Box_GetWhatsAppGroupLinksfromweb` | `txtGetWhatsAppGroupLinksfromweb` | `GetWhatsAppGroupLinksfromweb` | `grabnow` |
| Group tools | `Box_AutoGroupJoiner` | `txtAutoGroupJoiner` | `AutoGroupJoiner` | `startnow` |
| Group tools | `Box_BulkAddGroupMembers` | `txtBulkAddGroupMembers` | `BulkAddGroupMembers` | `startnow` |
| Group tools | `Box_GroupFinder` | `txtGroupFinder` | `GroupFinder` | `startnow` |
| Group tools | `Box_BulkGroupGenerator` | `txtBulkGroupGenerator` | `BulkGroupGenerator` | `startnow` |
| Automations and filtering | `Box_WhatsAppAutoreplyBot` | `txtWhatsAppAutoreplyBot` | `WhatsAppAutoreplyBot` | `startnow` |
| Automations and filtering | `Box_WhatsAppNumberFilter` | `txtWhatsAppNumberFilter` | `WhatsAppNumberFilter` | `startnow` |
| Automations and filtering | `Box_WhatsAppWarmer` | `txtWhatsAppWarmer` | `WhatsAppWarmer` | `startnow` |
| Automations and filtering | `Box_WhatsAppWarmerGroup` | `txtWhatsAppWarmerGroup` | `WhatsAppWarmerGroup` | `startnow` |
| Automations and filtering | `Box_Scheduler` | `txtScheduler` | `Scheduler` | `startnow` |
| Lead generation | `Box_GoogleMagDataExtractor` | `txtGoogleMagDataExtractor` | `GoogleMagDataExtractor` | `grabnow` |
| Lead generation | `Box_WebsiteEmailMobileExtractor` | `txtWebsiteEmailMobileExtractor` | `WebsiteEmailMobileExtractor` | `startnow` |
| Lead generation | `Box_SocialMediaExtractor` | `txtSocialMediaExtractor` | `SocialMediaExtractor` | `startnow` |
| Lead generation | `Box_GoogleContactCSVGenerator` | `txtGoogleContactCSVGenerator` | `GoogleContactCSVGenerator` | `startnow` |

Heading ids: `txt_DataExtractor`, `txt_Grouptools`, `txt_Automations_n_Filtrations`, `txt_LeadGenerationtools`.

Also kept:

- Classes `grabnow` (6 cards) and `startnow` (13 cards). They are hidden on purpose (see section 3).
- The functions `changeLabel`, `changeLabelByClass` and `setEnableDesable`, unchanged. The original inline script blocks are identical to the new ones apart from whitespace.
- The commented-out "Bulk Group Links Verify" card, with its id and data-id `GroupLinkVerify`.

Not on the page, and not added (they were not on it before either): `Box_AutoGMapExtract`, used by `setEnableDesableTools`, and the `AutoGMapExtract` case in the click handler. See section 5.

**Data-id check:** the set of data-id values is identical before and after (19 values, no added or removed value). Each card went from 3 data-id attributes to 4 with the same value, because the new visible "Open" label carries the data-id too. Both lists are in `C:\Users\2ww\AppData\Local\Temp\opencode\tools-page\dataid-before-after.txt`.

## 2. Card titles and new descriptions

Titles are the existing HTML text. The descriptions are new, one sentence each. Every button says "Open".

**Data extractors.** Collect contacts and members from groups.

| Title | Description |
|---|---|
| Get Group Members | Save the member list of a WhatsApp group chat to a file. |
| Contact List Grabber | Collect all saved contacts and their numbers from WhatsApp into a file. |
| Grab Active Group Members | Collect the members who are active in a group chat. |
| Grab Chat List | Collect the list of your WhatsApp chats into a file. |
| Poll Report | Read the results of a WhatsApp poll and save them to a file. |

**Group tools.** Join, create and find groups.

| Title | Description |
|---|---|
| Get WhatsApp Group Links from web | Collect WhatsApp group invite links from web pages you open. |
| Auto Group Joiner | Join many WhatsApp groups from a list of invite links, with pauses between joins. |
| Bulk Add Group Members | Add a list of phone numbers to a group you manage, with pauses between adds. |
| Group Finder | Search for public WhatsApp groups by keyword, then send them to Auto Group Joiner. |
| Bulk Group Generator | Create a batch of new WhatsApp groups automatically, with pauses between them. |

**Automations and filtering.** Auto-replies, number checks and warm-up.

| Title | Description |
|---|---|
| WhatsApp Autoreply Bot | Reply to incoming WhatsApp messages automatically, using rules you set. |
| WhatsApp Number Filter | Check a list of phone numbers and keep only the ones that use WhatsApp. |
| WhatsApp Warmer | Warm up WhatsApp accounts by sending messages between them, one to one or one to many. |
| WhatsApp Group Warmer | Warm up an account by sending messages inside WhatsApp groups. |
| All Schedules | View, edit and track the campaigns you have scheduled to run later. |

**Lead generation.** Find businesses and contacts online.

| Title | Description |
|---|---|
| Google Map Data Extractor | Collect business details, such as website and social links, from Google Maps search results. |
| Website Email Mobile Extractor | Visit websites and collect the email addresses and mobile numbers listed on them. |
| Social Media Data Extractor | Search social media pages by keyword and collect the mobile numbers shown on them. |
| Google Contact CSV Generator | Turn a list of names and numbers into a CSV file you can import into Google Contacts. |

## 3. What changed

### HTML

- `<!DOCTYPE html>` added, so the page renders in standards mode. `<title>` changed from "UNTITLED" to "Tools". The `<br>` at the top of the body was removed.
- Header: title "Tools", subtitle "Pick a tool. Each one opens in its own window.", a search box (`#ypSearch`, placeholder and label "Search tools"), and a "No tools match" line (`#ypNoMatch`, hidden until needed).
- Section headings are `h2` with the same ids. Each one has its muted sentence in a sibling `<p>`. The sentence is outside the heading, so the app's `.text()` calls cannot wipe it.
- Each card is: `div.yp-item` (the `Box_` wrapper, 230px) > `div.card.yp-card` > icon (56px box) > `h5.card-title` (same id) > `p.yp-desc` (new) > one button.
- The button is `btn btn-primary yp-open` with `data-id`. It contains the icon `<i>` (same data-id), the visible label `span.yp-open-text` = "Open" (new, same data-id), and the original `span.grabnow` or `span.startnow`, kept but hidden with `yp-hide`. The app writes "Grab Now" or "Start Now" into those spans on each load, which is why they are hidden. The visible label stays "Open".
- Removed `data-toggle="modal"` from the buttons (no modal exists). The click path is still the app's MouseUp handler, unchanged.
- The Bootstrap `col-md-*` / `row` grid is replaced by flexbox.
- Zoom: the `zoom` and `zoom-out` classes are kept, so the existing JS works. The buttons moved into a small fixed box at the top right. Their icons are now "+" and "-", so they show without the Font Awesome CDN.
- "Google Mag Data Extractor" corrected to "Google Map Data Extractor" (typo; matches the app's English string). Trailing spaces removed from titles.
- All local image, CSS and JS references are kept (26 references, all present). The Font Awesome and popper CDN links are kept.

### CSS

- Removed: the legacy `.col-md-*`, `.full-width`, `.progress`, `.Poor`/`.Weak`/`.Good`/`.Better`/`.Best`/`.DontKnow` rules (none used by this page or by the app), the old `.yp-intro` styles, the absolute positioning of `.mainsection`, and the old `.btn-primary` overrides (replaced by the new button rules).
- One font stack, `"Segoe UI", Tahoma, Arial, sans-serif`, on the body and all page text. `!important` is used where MDB sets Roboto.
- Palette: navy `#1a237e` (title, headings, buttons), hover `#283593`, pressed `#101a5c`, text `#1b2440`, muted text `#5c6584`, card border `#dfe3ef`, page background `#eef1f8`.
- Card: white, 12px radius, 1px border, soft shadow `0 2px 6px rgba(26,35,126,.08)`. On hover, the shadow becomes `0 10px 22px rgba(26,35,126,.16)` and the card moves up 2px.
- Button: 36px high, full card width, navy, white 14px semibold text, 8px radius, `text-transform: none` (MDB's `.btn` is uppercase). Its hover, focus and pressed rules are more specific than MDB's `#5a95f5` and the app's injected `.btn-primary` colours (`setPrimaryColor`), so the navy stays.
- Grid: `.yp-grid` is flex with wrap. `.yp-item` is 230px wide with 16px spacing from margins. No CSS grid, no CSS variables, no `gap`, no `aspect-ratio`.
- Search box: 280x38 pill. The selector is `.yp-header .yp-search` because MDB's `input[type=search]` rule (width 100%, height 2.1rem, content-box) is more specific than a single class.
- Hidden states use `display:none !important`: `.yp-hide`, `.yp-item.yp-filtered` and `.yp-section.yp-section-empty`. The `!important` matters: a card hidden by the search stays hidden when the app calls `setEnableDesable(..., "True")`.

### JavaScript

- The two original inline blocks (zoom, and `changeLabel` / `changeLabelByClass` / `setEnableDesable` / keydown / keyup / contextmenu) are unchanged apart from whitespace.
- One new ES5 block for the search. On `keyup` and `input` in `#ypSearch`, it compares the trimmed, lower-cased query with each card's title text. Cards that don't match get `yp-filtered`. A section with no matches gets `yp-section-empty`. "No tools match" shows when nothing matches. Escape clears the box.
- The filter reads the title text on every keystroke, so it matches whatever text the app is showing (see section 5).

## 4. Verification

**Static checks** (script `C:\Users\2ww\AppData\Local\Temp\opencode\tools-page\check_html.py`):

- Tags balanced, no duplicate ids, all local references exist, ASCII only, CRLF line endings.
- Every id, class and data-id used by `setEnableDesableTools`, `setLanguages` and `Body_MouseDown11` in `WaSenderForm.cs` exists on the page. The only exceptions are `Box_AutoGMapExtract` and `AutoGMapExtract`, which were already missing before.
- Title and heading elements contain text only, so `.text()` calls work.
- No `=>`, `let`, `const`, backtick or `class ` in the script blocks, and no grid, `var(`, `gap` or `aspect-ratio` in the CSS.

**Run in the IE11 engine.** The page was loaded in `mshta.exe` (MSHTML, document mode 11, the same engine as the WebBrowser control). Harness: `C:\Users\2ww\AppData\Local\Temp\opencode\tools-page\ie-test\` (`ypTools.hta`, `run-ie-test.ps1`). 38 of 38 checks pass:

- The app's English strings from `languages\English.json` applied through `changeLabel`, `changeLabelByClass` and `setEnableDesable`. No script errors, titles and headings update, the descriptions survive, all 19 visible labels still read "Open", and the hidden app labels stay hidden.
- Click test with `elementFromPoint`: the Open label and the button padding return the correct data-id for all 19 buttons, before and after the app labels.
- Layout: 230px cards, 36px buttons, 56px icons, 40px title boxes, equal card heights and aligned buttons in every row (0px difference), search box 280x38, zoom buttons at the top right.
- Search: "group" shows 8 cards; "zzz" shows "No tools match" and hides every section; "  SCHEDULE " (extra spaces, capitals) finds "All Schedules"; Escape clears; `setEnableDesable` still hides and shows cards.
- Zoom in and zoom out still change `.mainsection`.

Screenshots in `C:\Users\2ww\AppData\Local\Temp\opencode\tools-page\ie-test\`: `shot1.png` (top of the page), `shot2.png` (filter "group"), `shot3.png` (no match), `shot4.png` (bottom).

**Not run:** `dotnet build` (not allowed for this task) and the running app, so the page inside the real WinForms `webBrowser11` has not been seen. The app's `setPrimaryColor` CSS injection was not simulated. The button overrides beat the injected rules by specificity, which is an analysis, not a test.

## 5. Not finished, and for the lead

1. **The app overrides some text at runtime.** `setLanguages()` writes `Strings` values, from `languages\English.json`, into the headings, titles and labels every time the page loads. The HTML text is only the fallback. With the English file, the user will see these instead of the text in this page:

   | Element | Text on this page | Text the app shows (English.json) |
   |---|---|---|
   | Heading `txt_DataExtractor` | Data extractors | Data Extractors |
   | Heading `txt_Automations_n_Filtrations` | Automations and filtering | Automations & Filtration |
   | Heading `txt_LeadGenerationtools` | Lead generation | Lead Generation tools |
   | Title `txtGetGroupMembers` | Get Group Members | Get Group Member |
   | Title `txtGetWhatsAppGroupLinksfromweb` | Get WhatsApp Group Links from web | Grab WhatsApp Group Links from web page |
   | Title `txtWhatsAppAutoreplyBot` | WhatsApp Autoreply Bot | WhatsApp Auto Responder Bot |
   | Title `txtPollReport` | Poll Report | Get Poll Results |
   | Title `txtWebsiteEmailMobileExtractor` | Website Email Mobile Extractor | Website EMail Mobile Extractor |
   | Title `txtGoogleContactCSVGenerator` | Google Contact CSV Generator | Google Contacts CSV Generator |

   The other titles match the app's text. Descriptions and the "Open" labels are never overwritten. To show the text from this page in English, the keys in `languages\English.json` would need changing: `DataExtractors`, `AutomationsFiltrations`, `LeadGenerationtools`, `GetGroupMember`, `GrabWhatsAppGroupLinksfromwebpage`, `WhatsAppAutoResponderBot`, `GoogleContactsCSVGenerator`, `WebsiteEMailMobileExtractor`, `GetPollResults`. Those keys are shared with other windows, and language files are outside this task, so they were not changed. The search filter matches the text the app shows.
2. The descriptions were written from each tool's UI text and code, not by running each tool. Please check the wording.
3. `AutoGMapExtract` has no card. The C# has `Box_AutoGMapExtract` and a `case "AutoGMapExtract"`, but the page never had this card, so none was added.
4. The "Bulk Group Links Verify" card is still commented out, as before.
5. The app's copy of the page is the old one until the next build: `bin\Release\net48\HelpDocs\Dashboard.html`. `HelloWhats.csproj` copies `HelpDocs\**` with `PreserveNewest`, so the next build updates it.
6. The button icon (`fas fa-external-link-alt`) still comes from the Font Awesome CDN, as before. Offline, the icon is missing but the "Open" label still shows.
7. The project has no `AGENTS.md`, so nothing was updated there.

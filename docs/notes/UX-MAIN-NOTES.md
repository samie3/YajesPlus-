# Yajes Plus: main window UX notes (pass 2)

Scope: the main window (`HelloWhats\WaSenderForm.cs`), the rail, the dashboard, the tab strip, and the new `HelloWhats\UI\Main*.cs` helpers.
Not changed: license and activation code, IP and server logic, `UI\Theme.cs`, `UI\ToolStyle.cs`, `UI\SettingsStyle.cs`, every other form.
Event handler bodies, business rules, file paths and data bindings were kept. Only layout, styling, copy and the handler wiring named below changed.

**Not built and not run.** `dotnet build` was not run (the lead builds). Please build and check at 1280x800 and 1920x1080. A pre-change copy of the designer file is at `C:\Users\2ww\AppData\Local\Temp\opencode\WaSenderForm.orig.cs` for diffing.

---

## 1. Files

| File | Status | What changed |
|---|---|---|
| `HelloWhats\WaSenderForm.cs` | edited | Class is now `public partial class`. Designer converted (see section 2). Old layout methods removed (moved to `UI\MainWindow.cs`). Small edits to `initLanguage`, `tabMain_SelectedIndexChanged`, `open_atachment_contaxt_menu`, `Dispose`. Form size, padding and window state. |
| `HelloWhats\UI\NavRail.cs` | rewritten | Left rail: brand block, 7 nav items (44 px), active state with 4 px white accent bar, footer with WhatsApp status dot and version line. |
| `HelloWhats\UI\DashboardPanel.cs` | rewritten | Welcome heading, 4 step cards (number badge, title, live status, one action), quick links row. |
| `HelloWhats\UI\TabButtonBar.cs` | rewritten | Message 1-5 tab strip now uses plain buttons styled with `Theme`. Public API unchanged (`SetLabels`). |
| `HelloWhats\UI\CampaignStepper.cs` | **not edited, now unused** | The stepper is no longer shown. The file still compiles. Delete it if you agree. |
| `HelloWhats\UI\MainCard.cs` | new | White card with `Theme.Border` outline. Replaces `MaterialCard` in the designer. |
| `HelloWhats\UI\MainPreview.cs` | new | WhatsApp-style bubble (`Theme.Bubble`) that wraps the message text. Shows a placeholder when empty. |
| `HelloWhats\UI\MainStyle.cs` | new | Shared constants (24 px margin, 232 px rail, 64 px top bar), badge, flow panel, toolbar wrap helper, grid styling. |
| `HelloWhats\UI\MainEditor.cs` | new | Class `MessageEditor`. One editor used by both the contacts message and the campaign message: tab strip, formatting buttons, text boxes, counter, "Insert name", "More options" (attachments and polls), optional Edit/Done toggle and preview. |
| `HelloWhats\UI\MainWindow.cs` | new | `public partial class WaSenderForm`. All new page layout, copy, navigation, live status and button handlers. |

Design colours, fonts and button styles come only from `UI\Theme.cs` (`StylePrimary`, `StyleSecondary`, `StyleDanger`, `Navy`, `NavyDeep`, `NavyHover`, `Canvas`, `Surface`, `Border`, `Ink`, `InkMuted`, `Success`, `Warning`, `Bubble`, and the font set).

---

## 2. WaSenderForm.cs, method and region changes

### 2a. Designer (`InitializeComponent`)
- 34 `MaterialSkin.Controls.MaterialButton` fields became `System.Windows.Forms.Button`. Field declarations and `new` lines changed. Same names, same `Click` bindings, same `Location` and `Size`.
- 6 `MaterialCard` fields became `HelloWhats.UI.MainCard` (`materialCard1` to `materialCard6`). Same names.
- MaterialSkin-only properties removed from the converted controls: `Density`, `Depth`, `DrawShadows`, `HighEmphasis`, `Icon`, `MouseState`, `NoAccentTextColor`, `Type`, `UseAccentColor`, `BackgroundImage` (about 296 lines). Icons were dropped from the buttons (text-only buttons per the design).
- Not converted, still MaterialSkin: `MaterialTabControl` (tabMain, materialTabControl1/2), `MaterialTabSelector` (hidden, replaced by the tab strip), `MaterialMultiLineTextBox2` (message boxes), `MaterialCheckbox` (now hidden), the custom `Int32TextBox`, the `DataGridView` grids. Plain `Button`s already in the file (button1 to button8, the formatting buttons) were not changed.
- Form: `ClientSize` 1328x768 becomes **1280x800**. `MinimumSize` **1100x700** (new). `Padding` `(2,52,2,2)` becomes **`(0,52,0,0)`**. `WindowState` `Maximized` becomes **`Normal`**. `StartPosition` is still CenterScreen.

### 2b. Methods removed from WaSenderForm.cs (replaced in `UI\MainWindow.cs`)
`ApplyModernLayout`, `CreateMessageTabBar`, `ApplyMessageTabLabels`, `ApplyCampaignPageLayout` (stepper placement), `CreateMainScreenHelpers`, `CreateNoteLabel`, `ApplyMainScreenCopy`, `RefreshMainScreens`, `ShowMainView`, `LayoutContactsMessagePage`, `LayoutCampaignsPage`, `LayoutCardContents`, `LayoutMessageHeader`, `NavigateTo`, `ActiveMessageLength` (unused now).

### 2c. Fields and statics removed
`contactsStepper`, `groupsStepper`, `lblCampaignTitle`, `lblCampaignIntro`, `lblMsgHint`, `lblMsgHintGroup`, `NavKeysByTab`.

### 2d. Small edits in place
- `tabMain_SelectedIndexChanged`: the nav highlight block was replaced by `UpdatePageHeader();`. The `lblSection` text lines are unchanged.
- `initLanguage`: the nine local variables that hold attachment buttons changed type from `MaterialButton` to `Button`. `label1.Text` now reads `"Version " + ...` (was just the version number).
- `open_atachment_contaxt_menu`: casts `sender` to `Control` (was `MaterialButton`). Same behaviour; needed because the buttons are now plain `Button`s.
- `Dispose`: also disposes the new `liveTimer`.
- Unchanged and still called by the new code: `btnStart_Click`, `btnStartGroup_Click`, `materialButton35_Click` (Open WhatsApp), `materialButton34_Click` (Accounts), `materialButton31_Click_1` (Settings), `btnAutoGMap_Click`, all Excel import and sample handlers, add-file and add-poll handlers, `materialButton13_Click` and `materialButton14_Click` (the "+ Insert" menu), `materialButton1_Click` and `materialButton2_Click` (the old Clear buttons, now hidden), and the public methods used by the other forms (`clearAll`, `clearAllGroup`, `AddKeyMarker`, `RecievPoll`, and the rest).

### 2e. New or changed in `UI\MainWindow.cs` (partial class `WaSenderForm`)
- **Setup:** `ApplyModernLayout` (rewritten: rail, top bar, both pages, dashboard, subscriptions, layout, live timer), `SubscribeMainRefresh` (row add and remove, message `TextChanged`, tab changes call `RefreshMainScreens`), `HideTabHeaders` (tab headers hidden with `ItemSize` 0x1), `NewButton`, `StyleAddButtons`, `CreateNote`, `StyleCardTitle`, `StyleCount`, `CreateMessageTabBar`, `ApplyMessageTabLabels` (compact numbers under a 600 px card width), `AddFlowItems`.
- **Builders:** `BuildTopBar`, `BuildContactsPage`, `BuildHelpCard`, `BuildPreviewCard`, `BuildContactsPacing`, `BuildCampaignsPage`, `BuildCampaignPacing`, `BuildToolsPage`, `BuildDashboard`.
- **Layout:** `LayoutMainWindow` (rail, top bar, tab area), `LayoutTopBar`, `RightColumnWidth`, `LayoutContactsMessagePage`, `LayoutCampaignsPage`, `LayoutToolsPage`, `LayoutGridCard`, `LayoutHelpCard`, `LayoutPreviewCard`, `LayoutPacingCard`.
- **Navigation:** `UpdatePageHeader` (title, subtitle, nav highlight, top-bar Start visibility), `CurrentPageKey`, `ShowMainView`, `NavigateTo` (keys: dashboard, contacts, message, campaigns, tools, browser, start, accounts, settings).
- **State:** `RefreshMainScreens` (counts, empty states, character counts, previews, dashboard status, rail status), `AnyContactMessageWritten`, `ActiveContactMessageBox`, `ActiveGroupMessageBox`, `RefreshLiveStatus` (timer every 1.5 s), `FindRunningCampaign`, `ClickCampaignButton`.
- **Actions:** `InsertNamePlaceholder` (inserts `[NAME]` at the caret), `ConfirmClear`, `btnClearContacts_Click` (new), `btnClearGroups_Click` (new), `btnEditGroupMessage_Click` (new).
- **Copy:** `ApplyMainScreenCopy` (called from `initLanguage`, so it wins over the language strings, as before).

---

## 3. Layout (1280x800, and the 1100x700 minimum)

- **Window:** 1280x800 default, 1100x700 minimum. Padding 24 px. Gaps 16 px. Canvas `Theme.Canvas`.
- **Chrome:** the MaterialSkin action bar (navy, primary colour) and its window buttons stay as they are. The top bar and rail start at `Padding.Top` (52 px in the designer). The layout reads `Padding.Top` at run time, so a different action bar height only needs that one value changed.
- **Rail:** 232 px wide, `Theme.NavyDeep`. Brand block at the top. Nav items start at y=92, 44 px each. Footer: status dot and text, then the version line.
- **Top bar:** 64 px, white, 1 px bottom border. Title and subtitle at left. "Open WhatsApp" and "Start campaign" at right.
- **Dashboard:** heading, one sentence, four cards (min 180 px wide, 184 px high), quick links below.
- **Contacts view:** contacts card (left, toolbar, count, grid, empty state) and "How to prepare your file" card (right, 38% of content width, between 320 and 420 px).
- **Message view:** "Your message" card (left) with tab strip, formatting buttons, "+ Insert", editor, counter, "Insert name", "More options". Right column: "Preview" card on top, "Pacing" card (210 px) at the bottom.
- **Campaigns view:** Groups card (left, 300 to 380 px). Right column: "Your message" card on top and "Pacing" card at the bottom. Full-width bottom bar with Start campaign, Pause and Stop.
- **Tools:** a shortcuts strip (GMap Auto, Open WhatsApp) above the existing tools page.

---

## 4. User-visible text changes (old to new)

### Rail and top bar
| Where | Old | New |
|---|---|---|
| Rail brand | none | "Yajes Plus" (new), "WhatsApp messages, made simple" (new) |
| Nav tooltip, Message | "Write your message and start a campaign" | "Write your message and preview it" |
| Footer status | none | "WhatsApp: Not connected" / "WhatsApp: Connected" (new) |
| Footer version | "1.0.0" (the version number only) | "Version 1.0.0" (from `Application.ProductVersion`) |
| Top bar title | none (old section label was hidden) | Page name: Dashboard, Contacts, Message, Campaigns, Tools (new) |
| Top bar subtitle | none | Dashboard: "Four steps to send your first WhatsApp campaign." / Contacts: "Load the phone numbers you want to message." / Message: "Write what to send. [NAME] is replaced with each contact's name." / Campaigns: "Send one message to each WhatsApp group in the list." / Tools: "Extra utilities for groups, lead generation and automation." |
| Top bar button | "Browser" | "Open WhatsApp" (same handler) |
| Top bar button | "Start Campaign" | "Start campaign" (same handler). Hidden on the Campaigns page (the bottom bar's Start takes over). |
| "GMap Auto" button | in the top bar | moved to the Tools strip, text unchanged |
| Top bar "Accounts" and "Settings" | hidden | removed from the form. Still reachable from the rail. |
| Language dropdown | none existed in this form | nothing to remove |

### Dashboard
| Where | Old | New |
|---|---|---|
| Intro | "Send WhatsApp messages to your contacts in four simple steps." | Same, plus " Work through the cards from left to right." |
| Card 1 title | "Import contacts" | "Import contacts" (unchanged) |
| Card 2 title | "Write message" | "Write message" (unchanged) |
| Card 3 title | "Review" | "Connect WhatsApp" |
| Card 4 title | "Send" | "Send campaign" |
| Card action buttons | none (old tiles had no buttons) | "Import", "Write", "Connect", "Start" (Start is primary) |
| Card status (new) | none | "No contacts yet" / "1 contact loaded" / "N contacts loaded"; "No message yet" / "Message ready"; "Not connected" / "Connected"; "Add contacts and a message first" / "Ready when you are" |
| Action row | "Start Campaign", "Campaigns", "Accounts", "Settings" | "Quick links": "Contacts", "Message", "Tools" |

### Contacts
| Where | Old | New |
|---|---|---|
| Card heading | "Contacts" | "Contacts" (unchanged) |
| Upload button | "Upload Excel" | "Import from Excel" |
| Sample button | "Download sample Excel" | "Download sample file" |
| Clear button | none in the card (old "Clear" was in the pacing card and cleared everything) | "Clear list" (new, danger; asks "Remove all contacts from the list?" then clears only the contact list) |
| Count | "N contacts loaded" | "N contacts loaded" (unchanged); zero: "No contacts loaded yet" (new) |
| Empty state | "No contacts yet. Click Upload Excel to add phone numbers from a spreadsheet." | "No contacts yet. Click Import from Excel to load phone numbers from a spreadsheet." |
| "How to prepare your file" (new card) | none | 1. "Put one phone number in each row. Start with the country code and leave out the + sign, for example 15551234567." 2. "Optional: put the contact's name in column B. Use [NAME] in your message to insert it." 3. "Save the file as .xlsx (Excel Workbook), then click Import from Excel." Note: "Need an example? Click Download sample file." |

### Message
| Where | Old | New |
|---|---|---|
| Card heading | "Message" | "Your message" |
| Counter | "N characters" | "N characters" (unchanged; now under the editor) |
| Hint | "Click + to insert built-in variables, such as the contact's name." | removed. Replaced by "Insert name" and "+ Insert". |
| "+" button | icon only | "+ Insert" (same menu) |
| Insert name (new) | none | "Insert name" inserts `[NAME]` at the caret. `[NAME]` is the token the app already understands. The brief said `{name}`; the app's real token is `[NAME]`. |
| More options (new) | none (attachments and polls always visible) | "More options" label, toggle "Show attachments and polls" / "Hide attachments and polls" |
| Attachments box caption | "Optional extras: attachments" | "Attachments" |
| Polls box caption | "Optional extras: polls" | "Polls" |
| Add buttons | "Add file" / "Add Poll" | "Add file" / "Add poll" |
| Text box hint | "* Your first nessage", "Your second Message", etc. | "Type your message here." |
| Message tab labels | "Message 1" ... "Message 5" | unchanged (compact numbers when the card is under 600 px) |
| Preview (new) | none | "Preview", "How your message will look in WhatsApp.", placeholder "Your message will appear here as you type." (shown when empty) |

### Pacing (contacts, on the Message page; groups, on the Campaigns page)
| Where | Old | New |
|---|---|---|
| Card title | "Pacing (protects your account)" (already set at run time) | same |
| Row 1 | "Wait" [from] "to" [to] "seconds after every " [N] "messages" | "Pause after every" [N] "messages, for" [from] "to" [to] "seconds" (groups: "groups, for") |
| Row 2 | "Wait" [from] "to" [to] "seconds before every message" | "Wait between messages: from" [from] "to" [to] "seconds" (groups: "Wait between groups: from") |
| Note (new) | none | "Longer waits are safer for your WhatsApp account." |

### Campaigns
| Where | Old | New |
|---|---|---|
| Groups heading | "Groups" | "Groups" (unchanged) |
| Import and sample | "Upload Excel" / "Sample Excel" | "Import from Excel" / "Download sample file" |
| Clear list (new) | none in the card | "Clear list" (danger; asks "Remove all groups from the list?") |
| Count | "N groups loaded" | "N groups loaded" (unchanged); zero: "No groups loaded yet" |
| Empty state (new) | none | "No groups yet. Click Import from Excel to load groups from a spreadsheet. The sample file shows the layout." |
| Page intro | "Send one message to each WhatsApp group in the list. Keep this window open until it finishes." | top-bar subtitle "Send one message to each WhatsApp group in the list." + bottom note "Keep this window open until the campaign finishes." |
| Message card | "Message" | "Your message" |
| Counter | "N characters" | "N characters" (unchanged) |
| Edit button (new) | none | "Edit message" / "Done editing" (see section 5) |
| Bottom bar (new) | none | "Start campaign" (primary; same handler as before), "Pause" (secondary), "Stop" (danger) |

### Tools
| Where | Old | New |
|---|---|---|
| Strip (new) | none | "Shortcuts", "GMap Auto", "Open WhatsApp" (both existing handlers) |

### Message dialogs (new)
- "Clear list" confirmation (Yes / No): "Remove all contacts from the list?" and "Remove all groups from the list?"

---

## 5. Deviations from the brief, and why

1. **Campaigns "Edit message" does not switch to the Message page.** Group campaigns use their own message boxes (`materialTabControl1`). The Message page edits the contact campaign's message. Switching would have made "Edit message" edit the wrong message. Instead the button opens the group editor inside the "Your message" card, and "Done editing" closes it. The pacing card hides while the editor is open, to give the editor room. If you want the strict behaviour, the Message page needs a campaign-type switch. That is a larger change.
2. **Contacts pacing moved to the Message page** (right column, under Preview). The brief had no place for it, and without it the single-campaign pacing settings would be lost. Groups pacing is on the Campaigns page.
3. **Pause and Stop** press the running campaign window's own Pause and Stop buttons (`RunGroup.materialButton1` and `materialButton2`, found by name). They are enabled only while a `RunGroup` window is open. The existing Pause has no Resume, so it still cannot be undone.
4. **"Connected" is weaker than the wording suggests.** The app stores no login state. "Connected" means the WhatsApp Web window opened by this app is open. The user still has to scan the QR code. Please decide whether to keep the wording or change it to something like "WhatsApp: window open".
5. **Clear buttons.** The old "Clear" buttons (`materialButton1` and `materialButton2`) were hidden. They used to clear everything, including messages. Their handlers still exist, and `clearAll` and `clearAllGroup` still exist for the launchers. The new "Clear list" buttons only clear the list.
6. **Top-bar Start is hidden on the Campaigns page.** The bottom bar's Start takes over, so the page does not show two primary buttons.
7. **"Insert name" uses `[NAME]`,** the token the app already understands (`BuiltInVariable`). The brief said `{name}`.
8. **Message counter and preview** update on `TextChanged` of each message box. That event was subscribed in the old code too.

---

## 6. Not finished, or needs checking

- **Not compiled.** Every changed file was re-read for compile errors, but please build. Likely trouble spots: the designer conversion, `MessageEditor` object initialisers, and `ClickCampaignButton`'s `Controls.Find` on `RunGroup`.
- **Visual check still needed** at 1280x800 and 1920x1080, and at the 1100x700 minimum. Check: rail footer clipping, the top-bar subtitle at 1100 px, the compact message tab labels, the pacing sentences wrapping, the editor height when "More options" is open, and the Campaigns right column when the editor is open.
- **Header height assumption.** The chrome is 52 px (the designer's `Padding.Top`). `MaterialForm`'s action bar default is 40 px in MaterialSkin 2.3.1. If the bar looks wrong, change `Padding` in the designer. Everything else follows.
- **Language.** The new labels are hard-coded English in `ApplyMainScreenCopy`, not in `languages\*.json`. Arabic still sets RTL on the form (`Strings.ApplyRTL`), which has not been tested with this layout.
- **`CampaignStepper.cs` is unused.** Delete it if you agree.
- **Tab headers** are hidden with `ItemSize` 0x1 and `SizeMode` Fixed. This relies on MaterialSkin 2.3.1 behaving like a plain `TabControl`. Confirm the tabs don't show a strip.
- **`ActiveMessageLength` was removed.** If another partial file used it, the build will say so. None did in the search.
- **Status timer.** The live status refreshes every 1.5 seconds (`liveTimer`), and it stops with the form.
- **Copy and wiring to confirm by eye:** the "+ Insert" menu position, the format buttons (B, I, quote, S) and their hover colour, the bubble's rounded corners at narrow widths, and the "How to prepare your file" step spacing.
